# ShopSphere — Architecture & Technical Documentation

**ShopSphere** is a production-oriented, enterprise-grade e-commerce platform built with **ASP.NET Core 8 Web API (Clean Architecture)**, **Entity Framework Core 8 + Microsoft SQL Server**, and **Angular 19 (Standalone Components)**.

---

## 1. Platform Overview & Portals

ShopSphere serves three distinct, role-protected portals within a single modular monolith:

| Portal | Route | Roles | Key Capabilities |
|---|---|---|---|
| **Customer Storefront** | `/` *(redirects unauthenticated users to `/auth/login`)* | `Customer` *(and authenticated users)* | Home, Catalogue (search, category/brand/price filters, Featured Picks, sorting, pagination), Product Details (gallery, variants, verified reviews), Cart, Wishlist, Checkout (addresses, coupons, Mock/Razorpay payment), My Orders, Live Order Tracking (SignalR), PDF Invoice Download, Returns & Refunds (`/returns`), Profile, Edit Address, Change Password |
| **Admin Portal** | `/admin` | `SuperAdmin`, `Admin` | Revenue Dashboard (KPIs, Chart.js 6-month trend, top products, date-range sales report, Orders CSV export), Products CRUD (one-click **Featured Picks** toggle, image upload/URL, CSV export), Categories & Brands, Orders Management, Payment Monitoring, Coupons, Discount Campaigns, Review Moderation, Users & Role Management (`SuperAdmin`-protected escalation guard), Security Audit Trail |
| **Manager Portal** | `/manager` *(aliases: `/fulfillment`, `/operations`)* | `SuperAdmin`, `Admin`, `InventoryManager`, `OrderManager`, `DeliveryManager` | Dashboard KPIs & Low-Stock Banner, Order Processing, Warehouses (Create/Edit), Stock Management (**Allocate Stock**, **Stock Movements**, quick adjustments, Transaction History, Low-Stock filter), Shipments (Create, Carrier dispatch, Location Tracking notes), Returns (Approve & Restock, Refund, Reject + inspection notes), Real-Time **🔔 Low-Stock Notification Bell** |

---

## 2. System Architecture

ShopSphere uses a **Modular Monolith** following **Clean Architecture (Dependency Inversion)**. Dependencies always point inward toward `ShopSphere.Domain`.

```mermaid
flowchart TB
    subgraph Client["Angular 19 Standalone SPA"]
        CP["Customer Portal (/)"]
        AP["Admin Portal (/admin)"]
        MP["Manager Portal (/manager)"]
    end

    subgraph API["ShopSphere.API (Composition Root)"]
        BASE["BaseApiController (abstract)"]
        CTRL["Versioned REST Controllers (/api/v1)"]
        HUBS["SignalR Hubs (/hubs/orders, /hubs/inventory)"]
        MW["Middleware: Exception, SecurityHeaders, RateLimit, CORS, Serilog"]
    end

    subgraph APP["ShopSphere.Application (Contracts & Validation)"]
        DTO["DTOs & ApiResponse<T> / PagedResult<T>"]
        VAL["FluentValidation Validators"]
        PORTS["Port Interfaces (Payment, Email, Cache, PDF, Storage, Notifier)"]
    end

    subgraph DOM["ShopSphere.Domain (Pure Core — Zero External Deps)"]
        ENT["33 Entities & Enums"]
        VO["Value Object: Money"]
        STRAT["PricingStrategy Hierarchy & Factory"]
        RULES["Domain Exceptions & Repository/UoW Contracts"]
    end

    subgraph INFRA["ShopSphere.Infrastructure (Adapters & Persistence)"]
        EF["ShopSphereDbContext, Configs, Interceptor, Migrations"]
        SVC["Module Services (Auth, Catalog, Shopping, Order, Ops, Reporting)"]
        PAY["PaymentGatewayBase (Razorpay, Mock) & Factory"]
        ENT_ADP["Hybrid Redis/Memory Cache, MailKit, QuestPDF, Local Storage, Hangfire"]
    end

    subgraph BACKING["Backing Services"]
        SQL[("SQL Server")]
        REDIS[("Redis (Optional in Dev)")]
        SMTP["SMTP Server"]
    end

    Client -->|"REST / JWT / SignalR (via proxy in Dev)"| API
    API --> APP
    API --> INFRA
    APP --> DOM
    INFRA --> APP
    INFRA --> DOM
    EF --> SQL
    ENT_ADP --> REDIS
    ENT_ADP --> SMTP
```

### Layer Dependency Rules
| Project | Target | References | Responsibilities |
|---|---|---|---|
| `ShopSphere.Domain` | `net8.0` | *(none)* | Entities, base classes, value objects, strategies, enums, constants, domain exceptions, `IRepository<T>`, `IUnitOfWork` |
| `ShopSphere.Application` | `net8.0` | `Domain` | Feature contracts, DTOs, FluentValidation validators, Mapster profiles, `ApiResponse<T>`, `PagedResult<T>`, port interfaces |
| `ShopSphere.Infrastructure` | `net8.0` | `Application`, `Domain` | EF Core 8 `DbContext`, migrations, interceptors, `DevelopmentSeeder`, concrete services, gateways, caching, SMTP, PDF, background jobs |
| `ShopSphere.API` | `net8.0` | `Application`, `Infrastructure` | `BaseApiController`, V1 controllers, SignalR hubs, middleware, auth/RBAC policies, rate limiting, Swagger/OpenAPI, health checks |
| `ShopSphere.UnitTests` | `net8.0` | `Domain`, `Application`, `Infrastructure` | Fast isolated tests for OOP hierarchies, validators, security, and payments |
| `ShopSphere.IntegrationTests` | `net8.0` | `API`, `Application`, `Infrastructure` | `WebApplicationFactory<Program>` end-to-end HTTP pipeline tests |

---

## 3. OOP Concepts & Design Patterns

| Concept / Pattern | Implementation | Source File |
|---|---|---|
| **Abstract Classes & Inheritance** | `BaseEntity` → `AuditableEntity` → `FullAuditableEntity` | `src/ShopSphere.Domain/Common/` |
| **Abstract Controller Base** | `abstract class BaseApiController : ControllerBase` centralizes `CurrentUserId`, `IsPrivileged`, `ClientIp`, response helpers | `src/ShopSphere.API/Controllers/V1/BaseApiController.cs` |
| **Encapsulation & Value Objects** | `sealed record Money` enforces rounding, non-null uppercase currency, currency-mismatch guards, operator overloading (`+`, `-`, `*`) | `src/ShopSphere.Domain/ValueObjects/Money.cs` |
| **Strategy + Template Method** | `abstract class PricingStrategy` with `PercentagePricingStrategy`, `FixedAmountPricingStrategy`, `TieredBulkPricingStrategy` | `src/ShopSphere.Domain/Strategies/PricingStrategy.cs` |
| **Payment Template Method** | `abstract class PaymentGatewayBase : IPaymentGateway` with shared validation, constant-time HMAC helper, logging; subclasses: `MockPaymentGateway`, `RazorpayPaymentGateway` | `src/ShopSphere.Infrastructure/Payments/PaymentGateways.cs` |
| **Notification Template Method** | `abstract class NotificationChannelBase` with fault isolation & structured logging; subclass: `EmailNotificationChannel` | `src/ShopSphere.Infrastructure/Notifications/NotificationChannelBase.cs` |
| **Factory Pattern** | `PricingStrategyFactory`, `PaymentGatewayFactory` | `PricingStrategy.cs`, `PaymentGateways.cs` |
| **Compile-Time Polymorphism** | Overloaded `OkResponse<T>(data, message)` and `OkResponse(message)` | `BaseApiController.cs` |
| **Runtime Polymorphism** | `virtual`/`override` methods across `PricingStrategy`, `PaymentGatewayBase`, `NotificationChannelBase`, `GenericRepository<T>` | Across Domain & Infrastructure |
| **Repository & Unit of Work** | `IRepository<T>`, `IUnitOfWork`, retry-safe `ExecuteInTransactionAsync` | `src/ShopSphere.Infrastructure/Persistence/Repositories/` |
| **Dependency Injection** | Constructor injection across all layers; `AddApplication()`, `AddInfrastructure()`, `IOptions<T>`, `AddHttpClient<IPaymentGateway, RazorpayPaymentGateway>` | `DependencyInjection.cs` files & `Program.cs` |
| **`ActionResult<T>` vs `IActionResult`** | Typed `ActionResult<ApiResponse<T>>` for all JSON endpoints (clean Swagger schemas); `IActionResult` for PDF invoice streams, CSV downloads, raw webhook acks | `src/ShopSphere.API/Controllers/V1/` |

---

## 4. Database Architecture (SQL Server + EF Core 8)

ShopSphere manages **33 domain/enterprise tables** (plus `__EFMigrationsHistory` = **34 total tables**).

### Core Entity-Relationship Diagram

```mermaid
erDiagram
    Users ||--o{ UserRoles : has
    Roles ||--o{ UserRoles : assigned
    Users ||--o{ RefreshTokens : owns
    Users ||--o| CustomerProfiles : has
    Users ||--o{ Addresses : saves

    Categories ||--o{ Categories : parent_of
    Categories ||--o{ Products : categorizes
    Brands ||--o{ Products : manufactures
    Products ||--o{ ProductImages : displays
    Products ||--o{ ProductVariants : offers
    Products ||--o{ ProductReviews : receives

    Warehouses ||--o{ Inventory : stores
    Products ||--o{ Inventory : stocked_as
    Inventory ||--o{ StockTransactions : logs

    Users ||--o| Carts : owns
    Carts ||--o{ CartItems : contains
    Users ||--o| Wishlists : owns
    Wishlists ||--o{ WishlistItems : contains

    Users ||--o{ Orders : places
    Orders ||--o{ OrderItems : snapshots
    Orders ||--o{ OrderStatusHistory : tracks
    Orders ||--o{ Payments : paid_by
    Payments ||--o{ PaymentTransactions : attempts
    Orders ||--o{ Shipments : fulfilled_by
    Shipments ||--o{ ShipmentTracking : checkpoints
    Orders ||--o{ Returns : requested_for
    Returns ||--o{ ReturnItems : includes
    Coupons ||--o{ CouponUsage : redeemed_in
```

### Enterprise Data Integrity Decisions
- **Monetary Precision:** Global EF Core convention sets every `decimal` / `decimal?` to **`decimal(18,2)`**.
- **Client-Generated Guid Keys (`ValueGeneratedNever`):** Configured on all `BaseEntity.Id` properties in `ShopSphereDbContext.OnModelCreating` so EF Core always issues `INSERT` (never spurious `UPDATE` / `409 DbUpdateConcurrencyException`) for newly added child rows.
- **Optimistic Concurrency:** SQL Server `rowversion` (`byte[]`) on `Inventory`, `Orders`, `Payments`, `Coupons`, and `Carts`.
- **Soft Delete & Matching Query Filters:** Global `!IsDeleted` query filters on principals **and** matching filters on all dependent navigations (eliminating all EF Core query-filter warnings).
- **Split Queries:** `QuerySplittingBehavior.SplitQuery` prevents Cartesian explosion across multi-collection `Include` queries.
- **Automatic Auditing:** `AuditableEntityInterceptor` stamps `CreatedAt`, `UpdatedAt`, `CreatedBy`, `UpdatedBy` and converts physical deletes of `ISoftDeletable` entities into soft deletes.
- **Historical Snapshots:** `OrderItems` captures immutable product name, SKU, variant, image, unit price, tax rate, and line total; `Orders` captures serialized shipping/billing address snapshots.
- **Idempotency:** `WebhookEvents` enforces unique `(Provider, EventId)` to ignore duplicate Razorpay webhooks.

### Seeded Development Data
- **6 Roles**, **6 Dev Users**, **14 Categories**, **12 Brands**, **54 Products** (**18 Featured Picks**), **108 ProductImages** (using 10 local studio photos), **3 Warehouses**, **89 Inventory SKUs** (**14 intentionally low-stock**), **3 Discounts**, **4 Coupons** (`WELCOME10`, `SAVE500`, `FESTIVE15`, `TECH250`), **4 Sample Orders**, **5 Product Reviews**.

---

## 5. Security, Authentication & RBAC

| Mechanism | Details |
|---|---|
| **Password Hashing** | ASP.NET Core `PasswordHasher<User>` (PBKDF2 with random salt) |
| **JWT + Refresh Rotation** | Short-lived HMAC-SHA256 access tokens + opaque refresh tokens stored as SHA-256 hashes; reuse of a revoked token revokes all active tokens for that user |
| **HttpOnly Cookie** | Refresh token issued as `HttpOnly`, `SameSite=Lax`, `Secure` (on HTTPS) |
| **Brute-Force Protection** | Account lockout (5 failed attempts → 15-minute lock) + Fixed-Window rate limiter on `/auth/*` (`20 req/min`) |
| **RBAC Authorization** | 6 roles (`SuperAdmin`, `Admin`, `Customer`, `InventoryManager`, `OrderManager`, `DeliveryManager`) enforced by policies; resource ownership checks prevent cross-customer data access; non-`SuperAdmin` admins cannot assign/modify `SuperAdmin` |
| **Payment Security** | Server-side constant-time HMAC-SHA256 verification (`CryptographicOperations.FixedTimeEquals`) + idempotent webhook tracking; zero raw card storage |
| **CSV Formula Injection** | RFC-4180 escaping with leading-character neutralization (`=`, `+`, `-`, `@`) on all CSV exports |
| **Security Headers** | `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy` |
| **Audit Logging** | Security and auth events recorded in `AuditLogs` with actor, action, entity, IP, and timestamp |

---

## 6. Real-Time, Caching, Documents & Background Jobs

- **SignalR Hubs:**
  - `/hubs/orders` — pushes `OrderStatusUpdated` to customer order pages in real time
  - `/hubs/inventory` — pushes `LowStockAlert` to Admin & Manager notification bells whenever stock is adjusted or reserved below reorder level
- **Hybrid Caching (`HybridCacheService`):** Uses **Redis** when `Redis:Enabled=true` and seamlessly falls back to in-memory distributed cache during local development.
- **PDF Invoices (`QuestPdfInvoiceGenerator`):** Generates downloadable A4 tax invoices with line-item snapshots, taxes, discounts, and totals.
- **Background Jobs (`Hangfire`):** Hourly low-stock scan and daily cleanup of expired/revoked refresh tokens (enabled via `Hangfire:Enabled=true`).
- **Email (`MailKit` `4.16.0`):** Patched against `GHSA-9j88-vvj5-vhgr`; logs email summaries cleanly when SMTP host is unconfigured in Development.
- **Structured Logging (`Serilog`):** Console + daily rolling file sink (`logs/shopsphere-.log`).
- **Health Checks:** `/health/live` (process liveness) and `/health/ready` (SQL Server + optional Redis readiness).

---

## 7. Frontend Architecture (Angular 19 Standalone)

```text
frontend/shopsphere-ui/
├── proxy.conf.json          # Proxies /api, /hubs, /images, /uploads -> https://localhost:7100
├── src/environments/        # environment.ts (relative /api/v1), environment.prod.ts
└── src/app/
    ├── core/
    │   ├── auth/            # Signal-based AuthService (login, register, refresh, role helpers)
    │   ├── guards/          # authGuard (login-first), roleGuard (RBAC portal protection)
    │   ├── interceptors/    # loadingInterceptor, authInterceptor, errorInterceptor (auto refresh retry)
    │   ├── models/          # Strongly typed DTO & status label definitions
    │   └── services/        # ApiService, SignalRService, NotificationService, LoadingService
    ├── shared/components/   # ProductCard, RatingStars, StatusBadge, EmptyState
    ├── layouts/             # CustomerLayout (sticky search/cart), PortalLayout (sidebar + 🔔 alerts bell)
    └── features/
        ├── auth/            # Login, Register, Forgot/Reset Password
        ├── customer/        # Home, Catalog, ProductDetail, Cart, Wishlist, Checkout, Orders, OrderDetail, MyReturns, Profile
        ├── admin/           # Dashboard (Chart.js + Sales Report), Products, CatalogMeta, Orders, Payments, Coupons, Discounts, Reviews, Users, AuditLogs
        └── operations/      # Manager: Dashboard, Warehouses, Inventory/Allocation/Movements, Shipments, Returns
```

---

## 8. Testing, CI/CD & Deployment

- **Automated Backend Tests:**
  - `tests/ShopSphere.UnitTests` — **13 tests** covering `Money`, `PricingStrategy`, `PaymentGatewayBase`/`Factory`, `JwtTokenService`, `PasswordHasherService`, `MockPaymentGateway`, FluentValidation validators, and domain smoke tests.
  - `tests/ShopSphere.IntegrationTests` — **3 `WebApplicationFactory<Program>` tests** covering `/health/live`, `/api/v1/system/status`, and `401 Unauthorized` on protected endpoints.
- **Containers:** Multi-stage Dockerfiles for both API (`aspnet:8.0`, non-root user) and UI (`nginx:1.27-alpine` with reverse proxy), orchestrated in [docker-compose.yml](../docker-compose.yml) alongside SQL Server 2022 and Redis 7.
- **CI/CD:** [ci-cd.yml](../.github/workflows/ci-cd.yml) runs .NET restore/build/unit/integration tests, Angular production build, and Docker image verification on `main`.
- **Related Docs:** [API Reference](api-reference.md) · [Deployment & Migrations Guide](deployment.md) · [Environment Template](../.env.example)

