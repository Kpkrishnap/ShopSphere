using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Features.Auth;
using ShopSphere.Application.Features.Catalog;
using ShopSphere.Application.Features.Enterprise;
using ShopSphere.Application.Features.Operations;
using ShopSphere.Application.Features.Orders;
using ShopSphere.Application.Features.Shopping;
using ShopSphere.Domain.Interfaces;
using ShopSphere.Infrastructure.BackgroundJobs;
using ShopSphere.Infrastructure.Caching;
using ShopSphere.Infrastructure.Documents;
using ShopSphere.Infrastructure.Email;
using ShopSphere.Infrastructure.Identity;
using ShopSphere.Infrastructure.Notifications;
using ShopSphere.Infrastructure.Options;
using ShopSphere.Infrastructure.Payments;
using ShopSphere.Infrastructure.Persistence;
using ShopSphere.Infrastructure.Persistence.Interceptors;
using ShopSphere.Infrastructure.Persistence.Repositories;
using ShopSphere.Infrastructure.Persistence.Seed;
using ShopSphere.Infrastructure.Services;
using ShopSphere.Infrastructure.Storage;

namespace ShopSphere.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<RazorpayOptions>(configuration.GetSection(RazorpayOptions.SectionName));
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));

        var dbOptions = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()
                        ?? new DatabaseOptions();

        var connectionString = configuration.GetConnectionString(dbOptions.ConnectionStringName)
                               ?? throw new InvalidOperationException(
                                   $"Connection string '{dbOptions.ConnectionStringName}' is not configured.");

        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<ShopSphereDbContext>((serviceProvider, options) =>
        {
            var interceptor = serviceProvider.GetRequiredService<AuditableEntityInterceptor>();

            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.MigrationsAssembly(typeof(ShopSphereDbContext).Assembly.FullName);
                sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: dbOptions.MaxRetryCount,
                    maxRetryDelay: TimeSpan.FromSeconds(dbOptions.MaxRetryDelaySeconds),
                    errorNumbersToAdd: null);
                sqlOptions.CommandTimeout(dbOptions.CommandTimeoutSeconds);
                sqlOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });

            options.AddInterceptors(interceptor);

            if (dbOptions.EnableDetailedErrors)
                options.EnableDetailedErrors();
            if (dbOptions.EnableSensitiveDataLogging)
                options.EnableSensitiveDataLogging();
        });

        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<DevelopmentSeeder>();

        // Caching (Redis when enabled, memory distributed fallback for local dev)
        services.AddMemoryCache();
        var redisOptions = configuration.GetSection(RedisOptions.SectionName).Get<RedisOptions>() ?? new RedisOptions();
        if (redisOptions.Enabled && !string.IsNullOrWhiteSpace(redisOptions.ConnectionString))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisOptions.ConnectionString;
                options.InstanceName = redisOptions.InstanceName;
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }
        services.AddSingleton<ICacheService, HybridCacheService>();

        // Identity & security
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        // Enterprise ports
        services.AddScoped<IEmailService, MailKitEmailService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IInvoiceGenerator, QuestPdfInvoiceGenerator>();
        services.AddScoped<IPaymentGateway, MockPaymentGateway>();
        services.AddHttpClient<IPaymentGateway, RazorpayPaymentGateway>();
        services.AddScoped<PaymentGatewayFactory>();
        services.AddScoped<NotificationChannelBase, EmailNotificationChannel>();
        services.AddScoped<ShopSphereBackgroundJobs>();

        // Feature services
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IShoppingService, ShoppingService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOperationsService, OperationsService>();
        services.AddScoped<IEnterpriseReportingService, EnterpriseReportingService>();

        return services;
    }
}
