# ShopSphere — .NET 8, ASP.NET Core, EF Core, SQL Server & Angular 19 A–Z Theory Guide

A complete, interview-ready A–Z reference handbook mapped to real code in **ShopSphere**.

---

## Part 1: C# & .NET 8 (A–Z)

### Core Runtime & Memory
- **CLR (Common Language Runtime):** Executes .NET programs — manages memory (GC), JIT compilation, type safety, exception handling, and threading.
- **IL & JIT:** C# compiles to **IL (Intermediate Language)** inside `.dll` assemblies; **JIT (Just-In-Time)** compiles IL to native CPU instructions at runtime.
- **CTS / CLS:** Common Type System (unified types across .NET languages) and Common Language Specification (interoperability rules).
- **Value Types vs Reference Types:**
  - *Value types* (`int`, `decimal`, `bool`, `DateTime`, `struct`, `enum`, `Guid`) hold data directly (typically on the stack or inline in objects).
  - *Reference types* (`class`, `record class`, `string`, `array`, `interface`, `delegate`) live on the **managed heap**; variables store a reference.
- **Boxing & Unboxing:** Wrapping a value type in `object` (allocates on heap — *avoid in hot loops*) and extracting it back.
- **`string` vs `StringBuilder`:** `string` is **immutable** (every `+` allocates a new string). Use `StringBuilder` for repeated appends (like `EnterpriseReportingService.ExportOrdersCsvAsync`).
- **Garbage Collection (GC):** Automatic heap cleanup using **Generations 0, 1, 2** + **LOH** (Large Object Heap, objects ≥ 85 KB).

### Language Essentials
- **Access Modifiers:**
  - `public` — accessible everywhere
  - `private` — declaring type only
  - `protected` — declaring type + subclasses (e.g., `BaseApiController.OkResponse`, `PaymentGatewayBase.ComputeHmacSha256`)
  - `internal` — same assembly (e.g., `CatalogService.CalculateEffectivePrice`)
  - `protected internal` — same assembly OR subclass anywhere
  - `private protected` — same assembly AND subclass
- **`const` vs `readonly` vs `static`:**
  - `const` — compile-time constant (implicitly static; primitives/strings only)
  - `readonly` — assigned at declaration or in constructor (runtime constant, e.g., injected fields)
  - `static` — belongs to the type itself, shared across instances
- **`class` vs `record` vs `struct`:**
  - `class` — reference equality, mutable by default (`Product`, `Order`)
  - `record` — **value equality**, concise immutable DTOs & value objects (`LoginRequest`, `Money`)
  - `struct` — small, short-lived immutable value types
- **`sealed`:** Prevents further inheritance (e.g., `sealed class AuthController`, `sealed record Money`). Allows JIT devirtualization.
- **`ref`, `out`, `in`, `params`:** `ref` (read/write by ref), `out` (must be assigned inside method), `in` (read-only by ref), `params` (variable argument count).
- **Generics & Constraints:** Type-safe reusable code without boxing — e.g. `IRepository<TEntity> where TEntity : BaseEntity`.
- **Nullable Reference Types (`#nullable enable`):** Compile-time warnings to prevent `NullReferenceException`.
- **`IDisposable` & `using`:** Deterministic cleanup for unmanaged resources (DB connections, streams, `SmtpClient`, `HttpResponseMessage`). Use `await using` for `IAsyncDisposable`.

### Delegates, LINQ & Collections
- **Delegates:** Type-safe function pointers.
  - `Action<T>` — returns `void`
  - `Func<T, TResult>` — returns a value
  - `Predicate<T>` — returns `bool`
  - `event` — encapsulated delegate multicast (subscribe/unsubscribe only from outside)
- **LINQ:**
  - **`IEnumerable<T>`** — in-memory execution (`Func<>`), fetches full rows first.
  - **`IQueryable<T>`** — translates expression trees (`Expression<Func<>>`) into **SQL** executed on SQL Server (used in EF Core `CatalogService.GetProductsAsync`).
  - **Deferred Execution:** `Where`, `Select`, `OrderBy` do NOT run SQL until materialized (`ToListAsync`, `FirstOrDefaultAsync`, `CountAsync`, `AnyAsync`).
  - `First` (throws if empty) vs `FirstOrDefault` (returns `null`/default) · `Single` (throws if 0 or >1) vs `SingleOrDefault` (throws if >1).
- **Key Collections:** `List<T>`, `Dictionary<K,V>` ($O(1)$ lookup), `HashSet<T>` (unique items), `ConcurrentDictionary<K,V>` (thread-safe, used in `UnitOfWork`), `IReadOnlyList<T>` (read-only contract).

### SOLID Principles
| Principle | Meaning | ShopSphere Example |
|---|---|---|
| **S — Single Responsibility** | One reason to change | `AuthService` (auth), `CatalogService` (catalog), `QuestPdfInvoiceGenerator` (PDFs) |
| **O — Open / Closed** | Open for extension, closed for modification | Add new `PricingStrategy` subclass (like `TieredBulkPricingStrategy`) without editing existing strategies |
| **L — Liskov Substitution** | Subclasses safely replace base class | `MockPaymentGateway` and `RazorpayPaymentGateway` both satisfy `PaymentGatewayBase` / `IPaymentGateway` |
| **I — Interface Segregation** | Small focused interfaces | `IEmailService`, `ICacheService`, `IInvoiceGenerator`, `IOrderNotifier` instead of one giant interface |
| **D — Dependency Inversion** | Depend on abstractions, not concretions | Controllers depend on `IOrderService`, `ICatalogService`, never on concrete EF Core classes |

### Async / Await & Concurrency
- **`async` / `await`:** Non-blocking I/O — frees the thread-pool thread while waiting on SQL Server, Redis, HTTP, or SMTP.
- **`Task` vs `Task<T>` vs `ValueTask<T>`:** `Task` (no return), `Task<T>` (returns `T`), `ValueTask<T>` (avoids heap allocation on frequently synchronous hot paths).
- **`CancellationToken`:** Propagated from Controller → Service → EF Core to cancel in-flight DB/HTTP work when a client disconnects.
- **Avoid `.Result` / `.Wait()`** (thread starvation & deadlocks) and **`async void`** (use only for UI event handlers; exceptions cannot be caught).
- **Thread-safety tools:** `ConcurrentDictionary`, `SemaphoreSlim`, `lock`, `Interlocked`, optimistic DB concurrency (`rowversion`).

---

## Part 2: ASP.NET Core 8 Web API (A–Z)

### Startup & Pipeline
- **`WebApplicationBuilder` & Kestrel:** Cross-platform, high-performance HTTP server configured in `Program.cs`.
- **Middleware Pipeline (order matters!):**
  1. `GlobalExceptionMiddleware` — catch all exceptions first
  2. `SecurityHeadersMiddleware` — add security headers
  3. `UseSerilogRequestLogging()` — structured request/response logs
  4. `UseSwagger()` (Development only) / `UseHsts()` (Production)
  5. `UseStaticFiles()` — serves `/images/products/*` and `/uploads/*`
  6. `UseHttpsRedirection()`
  7. `UseCors()`
  8. `UseRateLimiter()`
  9. `UseAuthentication()` *(who are you?)*
  10. `UseAuthorization()` *(what are you allowed to do?)*
  11. `MapControllers()` / `MapHub()` / `MapHealthChecks()`
- **`Use` vs `Map` vs `Run`:** `Use` calls `next()`, `Map` branches the pipeline by path, `Run` terminates it.
- **Middleware vs Filters:** Middleware wraps the entire HTTP pipeline; MVC Filters (`ActionFilter`, `ExceptionFilter`, `AuthorizationFilter`) run *after* routing inside MVC with access to action arguments/metadata.

### Dependency Injection (DI)
- **3 Lifetimes:** `AddSingleton` (1 per app), `AddScoped` (1 per HTTP request), `AddTransient` (new every injection).
- **Captive Dependency Trap:** **Never** inject a `Scoped` service (like `DbContext`) into a `Singleton` service! ASP.NET Core throws an exception in Development when `ValidateScopes` is enabled.
- **Keyed Services (.NET 8):** `AddKeyedScoped<IPaymentGateway, RazorpayPaymentGateway>("razorpay")` (alternative to factory/collection resolution).

### Configuration & Options
- **Configuration precedence (later overrides earlier):** `appsettings.json` → `appsettings.{Environment}.json` → `user-secrets` (Dev) → Environment Variables (`Jwt__SecretKey`) → Command-line args.
- **Options Pattern:**
  - `IOptions<T>` — Singleton; reads once at startup
  - `IOptionsSnapshot<T>` — Scoped; reloads per request on file change
  - `IOptionsMonitor<T>` — Singleton; live-reloads via `CurrentValue`

### REST, Routing & Responses
- **HTTP Verbs & Idempotency:**
  - `GET` (safe, idempotent) · `PUT` (replace, idempotent) · `DELETE` (idempotent) · `POST` (create, non-idempotent) · `PATCH` (partial update)
- **Status Codes:** `200 OK`, `201 Created`, `204 No Content`, `400 Bad Request`, `401 Unauthorized` (unauthenticated), `403 Forbidden` (authenticated but lacking role/permission), `404 Not Found`, `409 Conflict` (duplicate SKU / concurrency), `422 Unprocessable Entity`, `429 Too Many Requests`, `500 Internal Server Error`.
- **`ActionResult<T>` vs `IActionResult`:** `ActionResult<ApiResponse<T>>` gives typed OpenAPI/Swagger schemas on JSON APIs; `IActionResult` is ideal for `File(...)` downloads (PDF/CSV) and dynamic responses.
- **API Versioning:** URL segment `/api/v1/...` via `Asp.Versioning.Mvc`.
- **Rate Limiting:** Built-in `AddRateLimiter` fixed/sliding window or token bucket (`auth` policy: 20 req/min).
- **CORS:** Server policy controlling which browser origins (`http://localhost:4200`) may send cross-origin requests with credentials.

### Security & Enterprise Features
- **Authentication vs Authorization:** Authentication validates identity (JWT signature, issuer, audience, expiry); Authorization enforces claims/roles/policies/resource ownership.
- **JWT Structure:** `Header.Payload.Signature` (Base64URL encoded, signed with HMAC-SHA256 or RSA; **never put secrets/passwords in JWT payload** — it's encoded, not encrypted!).
- **Refresh Token Rotation:** Short-lived access token + opaque refresh token stored as SHA-256 hash; presenting a revoked token triggers reuse detection and revokes all active sessions.
- **SignalR:** Real-time bidirectional communication over WebSockets (fallback to Server-Sent Events / Long Polling) — used for `/hubs/orders` and `/hubs/inventory`.
- **Caching:** `IMemoryCache` (single-server RAM) vs `IDistributedCache` / **Redis** (shared across scaled servers).
- **Health Checks:** `/health/live` (is process running?) vs `/health/ready` (are SQL Server & Redis healthy?).
- **Serilog:** Structured logging with properties (`{OrderNumber}`, `{TraceId}`), console + rolling file sinks.
- **Hangfire:** Persistent SQL-backed background jobs (fire-and-forget, delayed, recurring cron).
- **`IHttpClientFactory`:** Prevents socket exhaustion and handles DNS rotation for outbound calls (e.g., Razorpay API).

---

## Part 3: Entity Framework Core 8 & SQL Server (A–Z)

### EF Core Concepts
- **Code-First vs Database-First:** ShopSphere uses **Code-First** (C# entities + `IEntityTypeConfiguration<T>` → Migrations → SQL Server).
- **Change Tracker States:** `Added` (`INSERT`), `Modified` (`UPDATE`), `Deleted` (`DELETE`), `Unchanged`, `Detached`.
- **Tracking vs `AsNoTracking()`:** Use `AsNoTracking()` on read-only queries (`CatalogService`, dashboards, exports) for faster execution and lower memory.
- **Client-Generated `Guid` Keys:** Call `.ValueGeneratedNever()` on `BaseEntity.Id` so EF Core always inserts newly attached child entities instead of mistakenly issuing `UPDATE` (`409 DbUpdateConcurrencyException`).
- **Loading Related Data:**
  - *Eager Loading:* `.Include()` / `.ThenInclude()`
  - *Split Queries:* `UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)` prevents Cartesian explosion on multiple collection includes
  - *Projection:* `.Select(x => new Dto(...))` (fastest — only queries needed columns)
- **N+1 Query Problem:** Executing 1 query for parent rows + N queries inside a loop for children. Fix with `.Include()` or `.Select()` projections.
- **Global Query Filters:** `.HasQueryFilter(e => !e.IsDeleted)` enforces soft deletes automatically — always define matching filters on dependent navigations to avoid EF Core warnings.
- **Optimistic Concurrency:** SQL Server `rowversion` (`byte[]`) checked in `WHERE RowVersion = @orig`; mismatch throws `DbUpdateConcurrencyException` → mapped to `409 Conflict`.
- **Transactions & Retry Strategy:** Wrap multi-step writes (checkout + stock reservation + coupon usage) inside `CreateExecutionStrategy().ExecuteAsync(...)` + `BeginTransactionAsync()`.
- **Interceptors:** `SaveChangesInterceptor` (`AuditableEntityInterceptor`) automatically populates audit timestamps/actors and converts deletes to soft deletes.

### SQL Server Essentials
- **ACID:** **A**tomicity (all or nothing), **C**onsistency (constraints upheld), **I**solation (concurrent txns don't corrupt), **D**urability (committed data survives crashes).
- **Normalization:**
  - **1NF:** Atomic column values, no repeating groups
  - **2NF:** 1NF + no partial dependency on part of a composite PK
  - **3NF:** 2NF + no transitive dependency between non-key columns
- **Indexes:**
  - **Clustered Index:** Physical sort order of table rows (1 per table — usually PK)
  - **Non-Clustered Index:** Separate B-tree pointing to rows (e.g., `Users.NormalizedEmail`, `Products.Sku`, `Orders.OrderNumber`)
  - **Filtered Index:** Index on a subset (`WHERE [ProductVariantId] IS NOT NULL`)
  - **Composite Index:** Multi-column index ordered by selectivity/query filter pattern (`CategoryId, BrandId, IsActive, BasePrice`)
- **Joins:** `INNER JOIN`, `LEFT JOIN`, `RIGHT JOIN`, `FULL OUTER JOIN`, `CROSS JOIN`, Self-Join (`Categories.ParentCategoryId`).
- **`DELETE` vs `TRUNCATE` vs `DROP`:** `DELETE` (DML, row-by-row, supports `WHERE`, triggers), `TRUNCATE` (DDL, resets identity, fast), `DROP` (removes table schema entirely).
- **SQL Injection Prevention:** Always use parameterized queries (EF Core does this automatically for LINQ; never concatenate user strings into raw SQL).
- **Monetary Precision:** Always store money as **`decimal(18,2)`**, never `float`/`double` (binary floating-point rounding errors).

---

## Part 4: Angular 19, TypeScript & RxJS (A–Z)

### TypeScript Essentials
- **`interface` vs `type`:** `interface` describes object shapes (extendable/mergeable); `type` also supports unions (`'success' | 'error'`), intersections (`A & B`), and tuples.
- **`any` vs `unknown` vs `never`:** `any` disables type checking (*avoid*); `unknown` forces type narrowing before use (safe); `never` represents unreachable values.
- **Utility Types:** `Partial<T>`, `Required<T>`, `Readonly<T>`, `Pick<T, K>`, `Omit<T, K>`, `Record<K, V>`.
- **Access Modifiers & Generics:** `public`, `private`, `protected`, `readonly`, `<T>` generics (`ApiResponse<T>`, `PagedResult<T>`).

### Angular 19 Architecture
- **Standalone Components:** No `NgModule` boilerplate; each component explicitly lists its own `imports: [...]` (`ProductCardComponent`, `CatalogComponent`).
- **Control Flow Syntax (Angular 17+):** Built-in `@if`, `@else`, `@for (...; track item.id)`, `@empty`, `@switch` (faster & cleaner than `*ngIf`/`*ngFor`).
- **Data Binding:**
  - Interpolation: `{{ product.name }}`
  - Property binding: `[disabled]="form.invalid"`
  - Event binding: `(click)="addToCart()"`
  - Two-way binding: `[(ngModel)]="search"`
- **Component Communication:**
  - Parent → Child: `@Input()` (or signal `input()`)
  - Child → Parent: `@Output() EventEmitter` (or `output()`)
  - Shared state: Injectable services with **Signals** or `BehaviorSubject` (`AuthService`, `ApiService`)
  - DOM/Child access: `@ViewChild('revChart')` (used for Chart.js canvas in `AdminDashboardComponent`)
- **Lifecycle Hooks (in order):**
  1. `constructor` (DI only — avoid HTTP calls)
  2. `ngOnChanges` (when `@Input()` changes)
  3. `ngOnInit` (initialization & API calls)
  4. `ngDoCheck` / `ngAfterContentInit` / `ngAfterViewInit`
  5. `ngOnDestroy` (cleanup subscriptions, timers, SignalR connections!)
- **Directives & Pipes:** Structural (`@if`/`@for`), Attribute (`[ngClass]`, `[ngStyle]`), Pipes (`date`, `number`, `currency`, `async`).
- **Change Detection:** `Default` checks entire component tree on events/timers (via `zone.js`); `OnPush` checks only on input reference change, event, `async` pipe, or **Signal** update (much faster!).

### Angular Signals (Modern Reactivity)
- **`signal(initial)`:** Writable reactive value (`currentUser`, `cartCount`, `lowStockAlerts`).
- **`computed(() => ...)`:** Derived memoized read-only signal (`isAuthenticated`, `isAdmin`, `isOperations`).
- **`effect(() => ...)`:** Runs side effects automatically when read signals change.

### Dependency Injection in Angular
- `providedIn: 'root'` — application-wide Singleton service (`AuthService`, `ApiService`, `NotificationService`).
- **`inject(Service)`** — modern functional injection (works in components, guards, and interceptors).
- Hierarchical injectors: Environment Injector (root) → Route Injector → Component Injector (`providers: [...]`).

### Forms
- **Template-Driven Forms:** `[(ngModel)]` with `FormsModule` (quick filters, simple search bars).
- **Reactive Forms:** `FormBuilder`, `FormGroup`, `FormControl`, `Validators` (`required`, `email`, `minLength`, `pattern`) — strongly typed, testable, preferred for Auth/Checkout/CRUD (`LoginComponent`, `RegisterComponent`).

### Routing, Guards & Interceptors
- **Lazy Loading:** `loadComponent: () => import('...').then(m => m.Component)` splits each page into its own JS chunk (`dist/shopsphere-ui`).
- **Route Guards:** Functional `CanActivateFn`:
  - `authGuard` (login-first check)
  - `roleGuard(['SuperAdmin', 'Admin'])` (RBAC portal protection)
- **HTTP Interceptors (`HttpInterceptorFn`):** Run around every `HttpClient` request:
  - `loadingInterceptor` — drives global top progress bar
  - `authInterceptor` — attaches `Authorization: Bearer <token>`
  - `errorInterceptor` — handles `401` with **single-flight refresh token deduplication** (`shareReplay(1)` + `finalize()`), replays queued requests, shows toast errors for non-401/404 errors.
- **Dev Proxy (`proxy.conf.json`):** Forwards `/api`, `/hubs`, `/images`, `/uploads` from `http://localhost:4200` to `https://localhost:7100` (`secure: false`), avoiding CORS & untrusted dev-cert issues.

### RxJS Essentials
- **`Observable` vs `Promise`:**
  - *Promise:* Single value, eager, not cancellable.
  - *Observable:* 0..N values over time, lazy (runs on `.subscribe()`), cancellable (`unsubscribe()`), rich operators.
- **Subjects:**
  - `Subject` — multicast, no initial/cached value
  - `BehaviorSubject` — holds latest value, emits immediately to new subscribers
  - `ReplaySubject` — replays last N values
- **Flattening Operators (Top Interview Question!):**
  - **`switchMap`** — cancels previous inner observable (search autocomplete, token retry)
  - **`mergeMap`** — runs all in parallel (independent requests)
  - **`concatMap`** — queues strictly in order (sequential writes)
  - **`exhaustMap`** — ignores new emissions until current finishes (prevent double-submit on login/pay buttons)
- **Other Key Operators:** `map`, `filter`, `tap`, `catchError`, `finalize`, `debounceTime`, `distinctUntilChanged`, `shareReplay(1)`.
- **Memory Leaks:** Always unsubscribe long-lived streams (use `async` pipe, `takeUntilDestroyed()`, or disconnect SignalR in `ngOnDestroy`).

### Performance, Build & Security
- **AOT (Ahead-of-Time Compilation):** Compiles HTML templates to JS during build (faster startup, catches template errors at build time).
- **Tree Shaking & Code Splitting:** Removes unused code and lazy-loads feature chunks (`126 kB` gzipped initial bundle in ShopSphere).
- **Budgets:** Enforced in `angular.json` to keep bundle sizes fast.
- **XSS Protection:** Angular automatically sanitizes `[innerHTML]` and interpolations `{{ }}`. Never bypass with `bypassSecurityTrustHtml` on untrusted user input.
- **CSP / Auth Storage Trade-off:** Refresh tokens use **`HttpOnly` cookies** (protected from JS/XSS theft); access tokens are short-lived (15–30 min) with automatic rotation.

---

## Related ShopSphere Guides
- [OOP, DI & Step-by-Step Study Guide](oop-and-di-study-guide.md)
- [Architecture & Technical Guide](architecture.md)
- [API Reference](api-reference.md)
- [Deployment & Migrations Guide](deployment.md)

