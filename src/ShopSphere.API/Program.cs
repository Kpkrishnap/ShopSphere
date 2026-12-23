using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using ShopSphere.API.Hubs;
using ShopSphere.API.Middleware;
using ShopSphere.API.Services;
using ShopSphere.Application;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Domain.Constants;
using ShopSphere.Infrastructure;
using ShopSphere.Infrastructure.BackgroundJobs;
using ShopSphere.Infrastructure.Options;
using ShopSphere.Infrastructure.Persistence;
using ShopSphere.Infrastructure.Persistence.Seed;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // =========================================================================
    // DEPENDENCY INJECTION (DI) — COMPOSITION ROOT
    // =========================================================================
    // ASP.NET Core built-in IoC container supports 3 service lifetimes:
    //   1. Singleton -> ONE instance shared for the entire app lifetime
    //                   (stateless, thread-safe: IHttpContextAccessor, IDateTimeProvider,
    //                    ICacheService, ITokenService, IPasswordHasherService, TypeAdapterConfig)
    //   2. Scoped    -> ONE instance per HTTP request
    //                   (request-bound / DbContext-backed: ShopSphereDbContext, IUnitOfWork,
    //                    ICurrentUserService, IOrderNotifier, IAuthService, ICatalogService,
    //                    IShoppingService, IOrderService, IOperationsService, IEnterpriseReportingService)
    //   3. Transient -> NEW instance EVERY time it is injected/requested
    //                   (lightweight stateless validators/helpers: FluentValidation validators
    //                    via AddValidatorsFromAssembly, typed HttpClient handlers)
    // =========================================================================

    // API-layer DI registrations
    builder.Services.AddHttpContextAccessor();                               // Singleton internally
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();   // Scoped (1 per HTTP request)
    builder.Services.AddScoped<IOrderNotifier, SignalROrderNotifier>();      // Scoped (1 per HTTP request)

    // Clean Architecture layer DI extension methods:
    //   - AddApplication()    -> FluentValidation (Scoped/Transient), Mapster (Singleton config + Scoped IMapper)
    //   - AddInfrastructure() -> DbContext, Repos, UoW, Auth, Caching, Payments, Email, PDF, Feature Services
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // JWT Authentication
    var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
    var jwtSecret = jwtOptions.SecretKey;
    if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
    {
        if (builder.Environment.IsDevelopment())
        {
            jwtSecret = "DEV_ONLY_REPLACE_WITH_USER_SECRETS_ShopSphere_JWT_Key_2026!";
            builder.Configuration["Jwt:SecretKey"] = jwtSecret;
        }
        else
        {
            throw new InvalidOperationException("Jwt:SecretKey must be configured via environment variables or vault in non-development environments.");
        }
    }

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = jwtOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtOptions.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            };

            // Allow SignalR clients to pass JWT via query string
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                    {
                        context.Token = accessToken;
                    }
                    return Task.CompletedTask;
                }
            };
        });

    // Policy-based RBAC Authorization
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(PolicyNames.RequireSuperAdmin, p => p.RequireRole(RoleNames.SuperAdmin))
        .AddPolicy(PolicyNames.RequireAdmin, p => p.RequireRole(RoleNames.SuperAdmin, RoleNames.Admin))
        .AddPolicy(PolicyNames.RequireOperations, p => p.RequireRole(RoleNames.SuperAdmin, RoleNames.Admin, RoleNames.InventoryManager, RoleNames.OrderManager, RoleNames.DeliveryManager))
        .AddPolicy(PolicyNames.RequireInventoryAccess, p => p.RequireRole(RoleNames.SuperAdmin, RoleNames.Admin, RoleNames.InventoryManager))
        .AddPolicy(PolicyNames.RequireOrderAccess, p => p.RequireRole(RoleNames.SuperAdmin, RoleNames.Admin, RoleNames.OrderManager))
        .AddPolicy(PolicyNames.RequireDeliveryAccess, p => p.RequireRole(RoleNames.SuperAdmin, RoleNames.Admin, RoleNames.DeliveryManager))
        .AddPolicy(PolicyNames.RequireCustomer, p => p.RequireRole(RoleNames.Customer));

    // Rate limiting (protects auth endpoints from brute force)
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddFixedWindowLimiter("auth", limiter =>
        {
            limiter.PermitLimit = 20;
            limiter.Window = TimeSpan.FromMinutes(1);
            limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            limiter.QueueLimit = 2;
        });
    });

    // Controllers & API Versioning
    builder.Services.AddControllers();
    builder.Services.AddSignalR();
    builder.Services.AddApiVersioning(options =>
    {
        options.DefaultApiVersion = new ApiVersion(1, 0);
        options.AssumeDefaultVersionWhenUnspecified = true;
        options.ReportApiVersions = true;
        options.ApiVersionReader = new UrlSegmentApiVersionReader();
    }).AddApiExplorer(options =>
    {
        options.GroupNameFormat = "'v'VVV";
        options.SubstituteApiVersionInUrl = true;
    });

    // Hangfire (optional toggle for test hosts / environments without SQL Server)
    var hangfireEnabled = builder.Configuration.GetValue("Hangfire:Enabled", false);
    var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection")
                            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

    if (hangfireEnabled)
    {
        builder.Services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(defaultConnection, new SqlServerStorageOptions
            {
                PrepareSchemaIfNecessary = true
            }));
        builder.Services.AddHangfireServer();
    }

    // CORS
    const string corsPolicyName = "ShopSphereCors";
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                         ?? ["http://localhost:4200"];
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(corsPolicyName, policy =>
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // Swagger / OpenAPI
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "ShopSphere API",
            Version = "v1",
            Description = "Enterprise E-Commerce Platform REST API (Customer, Admin & Operations Portals)"
        });

        var jwtScheme = new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Description = "Enter JWT Bearer token (e.g., Bearer {token})",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        };

        options.AddSecurityDefinition("Bearer", jwtScheme);
        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            { jwtScheme, Array.Empty<string>() }
        });
    });

    // Health checks
    var hcBuilder = builder.Services.AddHealthChecks()
        .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
        .AddSqlServer(defaultConnection, name: "sqlserver", tags: ["ready"]);

    var redisEnabled = builder.Configuration.GetValue("Redis:Enabled", false);
    var redisConn = builder.Configuration.GetValue<string>("Redis:ConnectionString");
    if (redisEnabled && !string.IsNullOrWhiteSpace(redisConn))
    {
        hcBuilder.AddRedis(redisConn, name: "redis", tags: ["ready"]);
    }

    var app = builder.Build();

    // Auto-migrate & seed in Development when enabled
    if (builder.Configuration.GetValue("Database:AutoMigrateOnStartup", false))
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopSphereDbContext>();
        await db.Database.MigrateAsync();
        var seeder = scope.ServiceProvider.GetRequiredService<DevelopmentSeeder>();
        await seeder.SeedAsync(seedSampleData: app.Environment.IsDevelopment());
    }

    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseMiddleware<SecurityHeadersMiddleware>();
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "ShopSphere API v1");
        });
    }
    else
    {
        app.UseHsts();
    }

    app.UseStaticFiles();
    app.UseHttpsRedirection();
    app.UseCors(corsPolicyName);
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();

    if (hangfireEnabled)
    {
        app.UseHangfireDashboard("/hangfire");
        RecurringJob.AddOrUpdate<ShopSphereBackgroundJobs>("low-stock-scan", j => j.ScanLowStockAsync(CancellationToken.None), Cron.Hourly);
        RecurringJob.AddOrUpdate<ShopSphereBackgroundJobs>("cleanup-refresh-tokens", j => j.CleanupExpiredRefreshTokensAsync(CancellationToken.None), Cron.Daily);
    }

    app.MapControllers();
    app.MapHub<OrderTrackingHub>("/hubs/orders");
    app.MapHub<InventoryAlertHub>("/hubs/inventory");

    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("live")
    });

    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = check => check.Tags.Contains("ready"),
        ResponseWriter = WriteHealthResponseAsync
    });

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "ShopSphere API terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

static Task WriteHealthResponseAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";
    var result = new
    {
        status = report.Status.ToString(),
        totalDurationMs = report.TotalDuration.TotalMilliseconds,
        checks = report.Entries.Select(entry => new
        {
            name = entry.Key,
            status = entry.Value.Status.ToString(),
            durationMs = entry.Value.Duration.TotalMilliseconds,
            error = entry.Value.Exception?.Message
        })
    };

    return context.Response.WriteAsync(JsonSerializer.Serialize(result));
}

public partial class Program;
