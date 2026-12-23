# ShopSphere Study Guide: Dependency Injection, OOP Concepts & Step-by-Step Flow

Use this guide to understand **every OOP pillar, DI lifetime, ASP.NET Core concept, and CLI command** inside ShopSphere — with real file paths from this repo.

---

## 1. Dependency Injection (DI) — Types & Lifetimes

**What is DI?** Instead of a class creating its own dependencies with `new`, ASP.NET Core's IoC container *injects* them through the constructor (**Constructor Injection**).

```csharp
// Bad (tightly coupled)
var service = new OrderService(new ShopSphereDbContext());

// Good (loose coupling via DI in ShopSphere)
public sealed class OrdersController(IOrderService orderService, IInvoiceGenerator invoiceGenerator) : BaseApiController
```

### The 3 DI Registration Lifetimes (`Program.cs` & `DependencyInjection.cs`)

| Lifetime | Method | Instances Created | ShopSphere Examples | When to Use |
|---|---|---|---|---|
| **Singleton** | `AddSingleton<TInterface, TImpl>()` | **1** for the entire app | `IDateTimeProvider`, `ITokenService`, `IPasswordHasherService`, `ICacheService`, `TypeAdapterConfig`, `IHttpContextAccessor` | Stateless, thread-safe, shared config/caching services |
| **Scoped** | `AddScoped<TInterface, TImpl>()` | **1** per HTTP request | `ShopSphereDbContext`, `IUnitOfWork`, `IRepository<>`, `ICurrentUserService`, `IOrderNotifier`, `IAuthService`, `ICatalogService`, `IShoppingService`, `IOrderService`, `IOperationsService`, `IEnterpriseReportingService`, `PaymentGatewayFactory`, `EmailNotificationChannel` | Services that hold per-request state or use EF Core `DbContext` |
| **Transient** | `AddTransient<TInterface, TImpl>()` | **New** every time requested | Lightweight stateless helpers / handlers (e.g. `HttpClient` message handlers, standalone validators/mappers) | Cheap, stateless, short-lived objects with zero shared state |

### Where DI Is Wired in ShopSphere
1. **Composition Root:** `src/ShopSphere.API/Program.cs`
   - Calls `AddScoped<ICurrentUserService, CurrentUserService>()` and `AddScoped<IOrderNotifier, SignalROrderNotifier>()`
   - Calls `AddApplication()` and `AddInfrastructure(builder.Configuration)`
2. **Application Layer:** `src/ShopSphere.Application/DependencyInjection.cs`
   - `AddValidatorsFromAssembly(assembly)` (FluentValidation)
   - `AddSingleton(typeAdapterConfig)` + `AddScoped<IMapper, ServiceMapper>()` (Mapster)
3. **Infrastructure Layer:** `src/ShopSphere.Infrastructure/DependencyInjection.cs`
   - Registers `DbContext`, repositories, `UnitOfWork`, caching, auth, email, PDF, payment gateways (`IEnumerable<IPaymentGateway>`), and all feature services.

### Types of DI (Theory)
- **Constructor Injection** *(used everywhere in ShopSphere — best practice)*
- **Method Injection** (`[FromServices] IInvoiceGenerator` directly on an action parameter)
- **Property Injection** *(avoid in ASP.NET Core; hides required dependencies)*

---

## 2. All OOP Concepts Mapped to Real ShopSphere Code

| OOP Concept | Definition | Real ShopSphere Example |
|---|---|---|
| **Encapsulation** | Hide internal state & protect invariants behind methods/properties | `Money` (`src/ShopSphere.Domain/ValueObjects/Money.cs`) keeps `Amount`/`Currency` read-only (`get;`), rounds automatically, and blocks invalid currency mixing via `EnsureSameCurrency()` |
| **Abstraction** | Expose *what* an object does, hide *how* it does it | **Abstract classes:** `BaseEntity`, `AuditableEntity`, `FullAuditableEntity`, `BaseApiController`, `PricingStrategy`, `PaymentGatewayBase`, `NotificationChannelBase` |
| **Inheritance** | Child classes reuse & extend parent class behavior | `BaseEntity` → `AuditableEntity` → `FullAuditableEntity` → `Product`, `Order`, `User` · `BaseApiController` → `AuthController`, `ProductsController`, `OrdersController`, `AdminController` · `PaymentGatewayBase` → `MockPaymentGateway`, `RazorpayPaymentGateway` |
| **Interface** | Pure contract declaring methods/properties with no state | `IRepository<T>`, `IUnitOfWork`, `IPaymentGateway`, `IEmailService`, `ICacheService`, `IInvoiceGenerator`, `IOrderNotifier`, `IAuthService`, `IOrderService` |
| **Runtime Polymorphism** (`virtual` / `override`) | Same base/interface call runs different subclass behavior at runtime | `PricingStrategy.ComputeRawDiscount(...)` runs `PercentagePricingStrategy`, `FixedAmountPricingStrategy`, or `TieredBulkPricingStrategy` · `PaymentGatewayBase.CreateGatewayOrderCoreAsync(...)` runs Mock or Razorpay |
| **Compile-Time Polymorphism** (Overloading) | Same method name with different parameter lists | `BaseApiController.OkResponse<T>(T data, string message)` vs `BaseApiController.OkResponse(string message)` |

### `ActionResult<T>` vs `IActionResult`
- **`ActionResult<ApiResponse<T>>`** — Used on JSON REST endpoints (`ProductsController`, `OrdersController`, `AdminController`). Gives Swagger/OpenAPI exact response types and compile-time safety.
- **`IActionResult`** — Used when returning non-JSON or polymorphic payloads: `File(...)` PDF invoice download, `File(...)` CSV export, raw webhook `Ok(new { received = true })`.

---

## 3. End-to-End Request Flow (Example: Customer Adds to Cart / Places Order)

```text
1. Browser (Angular 19)
   └─ User clicks "Add to Cart" → ApiService.addToCart(productId)
2. Angular HTTP Interceptors
   ├─ loadingInterceptor   → turns on top progress bar
   ├─ authInterceptor      → attaches Authorization: Bearer <JWT>
   └─ errorInterceptor     → if 401, calls refreshAccessTokenSingleFlight() & retries
3. Angular Dev Proxy (proxy.conf.json)
   └─ /api/v1/cart/items → https://localhost:7100/api/v1/cart/items
4. ASP.NET Core Middleware Pipeline (Program.cs)
   ├─ GlobalExceptionMiddleware  → converts exceptions to ApiResponse JSON
   ├─ SecurityHeadersMiddleware  → adds nosniff, DENY, Referrer-Policy
   ├─ UseSerilogRequestLogging() → logs method, path, status, ms
   ├─ UseRateLimiter()           → protects /auth/* (20 req/min)
   ├─ UseAuthentication()        → validates JWT signature, issuer, exp
   └─ UseAuthorization()         → enforces RBAC policy
5. Controller (inherits abstract BaseApiController)
   └─ CartController.AddItem(...) validates DTO via FluentValidation
6. Service Layer (injected via DI)
   └─ ShoppingService.AddCartItemAsync(...) checks stock, calculates price via PricingStrategyFactory
7. EF Core 8 & Interceptor
   ├─ AuditableEntityInterceptor → stamps CreatedAt/UpdatedAt/CreatedBy (or soft-delete IsDeleted=true)
   └─ ShopSphereDbContext        → executes SQL with ValueGeneratedNever() Guid PKs & RowVersion concurrency
8. Response
   └─ Controller returns OkResponse(cart) → ActionResult<ApiResponse<CartDto>> JSON → Angular updates cartCount signal
```

---

## 4. Step-by-Step Flow in Commands (PowerShell)

### A. First-Time Setup
```powershell
# 1. Start SQL Server LocalDB
sqllocaldb start MSSQLLocalDB

# 2. Install EF Core 8 CLI tool (one-time)
dotnet tool install --global dotnet-ef --version 8.*

# 3. Restore & build backend (.NET 8)
cd d:\ShopSphere
dotnet restore ShopSphere.sln
dotnet build ShopSphere.sln --no-restore

# 4. Install frontend dependencies (Angular 19)
cd d:\ShopSphere\frontend\shopsphere-ui
npm install
```

### B. Database Migration & Seed
```powershell
cd d:\ShopSphere

# Create a new migration after changing any entity
dotnet ef migrations add <MigrationName> `
  --project src/ShopSphere.Infrastructure `
  --startup-project src/ShopSphere.API `
  --output-dir Persistence/Migrations

# Apply migrations to LocalDB
dotnet ef database update `
  --project src/ShopSphere.Infrastructure `
  --startup-project src/ShopSphere.API

# Export idempotent SQL script for production DBA
dotnet ef migrations script --idempotent `
  --project src/ShopSphere.Infrastructure `
  --startup-project src/ShopSphere.API `
  --output docs/migrations-idempotent.sql
```

### C. Run Application
```powershell
# Terminal 1 — Backend API (https://localhost:7100/swagger)
cd d:\ShopSphere
dotnet run --project src/ShopSphere.API --launch-profile https

# Terminal 2 — Angular Frontend (http://localhost:4200)
cd d:\ShopSphere\frontend\shopsphere-ui
npm start
```

### D. Run Automated Tests
```powershell
cd d:\ShopSphere
dotnet test tests/ShopSphere.UnitTests/ShopSphere.UnitTests.csproj
dotnet test tests/ShopSphere.IntegrationTests/ShopSphere.IntegrationTests.csproj
```

### E. Push to GitHub
```powershell
cd d:\ShopSphere
git init -b main
git add .
git status
git commit -m "feat: ShopSphere enterprise e-commerce platform"
git remote add origin https://github.com/<username>/<repo>.git
git push -u origin main
```

---

## 5. `async` / `await` & `CancellationToken` in ShopSphere

**Why use `async` / `await`?**
When an API hits SQL Server, Redis, SMTP, or Razorpay, those are **I/O-bound** waits. `await` frees the ASP.NET Core thread-pool thread to serve other requests until the database/network responds — giving huge scalability under concurrent traffic.

```csharp
// Example from src/ShopSphere.API/Controllers/V1/AuthController.cs
[HttpPost("login")]
public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
    [FromBody] LoginRequest request,
    CancellationToken ct)
{
    await loginValidator.ValidateAndThrowAsync(request, ct);        // non-blocking validation
    var result = await authService.LoginAsync(request, ClientIp, ct); // non-blocking DB + hash work
    SetRefreshTokenCookie(result.RefreshToken, result.RefreshTokenExpiresAt);
    return OkResponse(result, "Signed in successfully.");
}
```

### Rules Followed in ShopSphere
- **`async Task<T>`** for actions/methods returning a value (`Task<OrderDetailDto>`).
- **`async Task`** for void-like async operations (`DeleteUserAsync`).
- **Pass `CancellationToken ct`** from controller → service → EF Core (`FirstOrDefaultAsync(ct)`, `SaveChangesAsync(ct)`) so if a client closes the tab or cancels the request, SQL work stops immediately.
- **Never block async code** with `.Result` or `.Wait()` (causes deadlocks / thread starvation).
- **Name async methods with the `Async` suffix** in services/repositories (`PlaceOrderAsync`, `GetProductsAsync`).

---

## 6. Routing (Backend ASP.NET Core + Frontend Angular)

### A. Backend Attribute Routing & API Versioning (`ShopSphere.API`)
All controllers inherit `BaseApiController`, which applies `[ApiController]` and `[ApiVersion("1.0")]`.

```csharp
[Route("api/v{version:apiVersion}/products")]  // Base route with URL segment versioning
public sealed class ProductsController : BaseApiController
{
    [HttpGet]                        // GET    /api/v1/products
    [HttpGet("{id:guid}")]           // GET    /api/v1/products/{guid}  (:guid route constraint)
    [HttpGet("slug/{slug}")]         // GET    /api/v1/products/slug/astraphone-15-pro-1
    [HttpPost]                       // POST   /api/v1/products
    [HttpPut("{id:guid}")]           // PUT    /api/v1/products/{guid}
    [HttpDelete("{id:guid}")]        // DELETE /api/v1/products/{guid}
    [HttpPost("{id:guid}/images")]   // POST   /api/v1/products/{guid}/images
}
```

**Multiple Route Aliases** (example in `OperationsController`):
```csharp
[Route("api/v{version:apiVersion}/manager")]
[Route("api/v{version:apiVersion}/fulfillment")]
[Route("api/v{version:apiVersion}/operations")]
```
**Parameter Binding Sources:**
- `[FromBody]` — JSON request body (`LoginRequest`, `PlaceOrderRequest`)
- `[FromQuery]` — URL query string (`?search=phone&pageSize=12&isFeatured=true`)
- `{id:guid}` — Route segment parameter with type constraint (`:guid` returns `404` automatically for invalid GUIDs)

**Endpoint Registration in `Program.cs`:**
- `app.MapControllers()` — REST controllers
- `app.MapHub<OrderTrackingHub>("/hubs/orders")` — SignalR WebSocket routes
- `app.MapHub<InventoryAlertHub>("/hubs/inventory")` — Low-stock alerts hub
- `app.MapHealthChecks("/health/live")` & `"/health/ready"` — Kubernetes / Azure probes

### B. Frontend Lazy-Loaded Routing (`frontend/shopsphere-ui/src/app/app.routes.ts`)
- **Guards:**
  - `authGuard` — redirects unauthenticated users straight to `/auth/login`
  - `roleGuard(['SuperAdmin', 'Admin'])` — blocks unauthorized users from `/admin`
  - `roleGuard(['SuperAdmin', 'Admin', 'InventoryManager', 'OrderManager', 'DeliveryManager'])` — protects `/manager`
- **Lazy Loading:** Every page uses `loadComponent: () => import(...).then(...)` so Angular downloads each page chunk only when visited.
- **Redirects & Wildcard:**
  - `/fulfillment` & `/operations` → redirect to `/manager`
  - `**` → fallback redirect to `''`

---

> Looking for the full A–Z theory reference? See **[.NET 8, ASP.NET Core, EF Core, SQL Server & Angular 19 A–Z Theory Guide](dotnet-angular-a-to-z-guide.md)**.


