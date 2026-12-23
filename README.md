<<<<<<< HEAD
# ShopSphere – Enterprise E-Commerce Platform

A full-stack, production-oriented e-commerce platform built with **ASP.NET Core 8 Web API (Clean Architecture)**, **Entity Framework Core 8 + SQL Server**, and **Angular 19 (Standalone Components)**.

## Solution Structure

- `src/ShopSphere.Domain` — Entities (33 tables), enums, constants, domain exceptions, repository/UoW contracts
- `src/ShopSphere.Application` — DTOs, FluentValidation validators, Mapster config, service & port interfaces
- `src/ShopSphere.Infrastructure` — EF Core 8 `DbContext`, configs, interceptors, repositories, JWT/RBAC, Razorpay & Mock payments, Hybrid Redis/Memory cache, MailKit SMTP, QuestPDF invoices, Hangfire jobs, `DevelopmentSeeder`
- `src/ShopSphere.API` — Versioned REST controllers (`/api/v1/...`), SignalR hubs (`/hubs/orders`, `/hubs/inventory`), Swagger/OpenAPI, Serilog, Rate Limiting, CORS, Health Checks
- `tests/ShopSphere.UnitTests` — xUnit + Moq + FluentAssertions unit tests
- `tests/ShopSphere.IntegrationTests` — `WebApplicationFactory<Program>` HTTP pipeline tests
- `frontend/shopsphere-ui` — Angular 19 standalone frontend for **Customer**, **Admin**, and **Operations** portals
- `docker-compose.yml` & `.github/workflows/ci-cd.yml` — Containerization and CI/CD pipeline
- `docs/deployment.md` — Migration commands, dev credentials, secrets, and Azure deployment guide

## Quick Start (Local Development)

### 1. Backend (.NET 8 API)
```powershell
sqllocaldb start MSSQLLocalDB
dotnet run --project src/ShopSphere.API
```
- Swagger UI: `https://localhost:7100/swagger`
- Health checks: `https://localhost:7100/health/live`, `https://localhost:7100/health/ready`
- Auto-migration & seeding (`54` products, `14` categories, `12` brands, `3` warehouses, coupons, orders, reviews) runs automatically in `Development`.

### 2. Frontend (Angular 19)
```powershell
cd frontend/shopsphere-ui
npm start
```
- Storefront: `http://localhost:4200`
- Admin Portal: `http://localhost:4200/admin`
- Manager Portal: `http://localhost:4200/manager`

### 3. Tests
```powershell
dotnet test tests/ShopSphere.UnitTests/ShopSphere.UnitTests.csproj
dotnet test tests/ShopSphere.IntegrationTests/ShopSphere.IntegrationTests.csproj
```

### 4. Dev Seed Credentials (Development Only)
| Role | Email | Password |
|---|---|---|
| SuperAdmin / Admin | `superadmin@shopsphere.local` | `SuperAdmin@123!` |
| Admin | `admin@shopsphere.local` | `Admin@123!` |
| Manager | `manager@shopsphere.local` | `Manager@123!` |
| Customer | `priya.sharma@example.com` | `Customer@123!` |

## Documentation
- [Architecture & Technical Guide](docs/architecture.md)
- [OOP, DI & Step-by-Step Study Guide](docs/oop-and-di-study-guide.md)
- [.NET 8 & Angular 19 A–Z Theory Guide](docs/dotnet-angular-a-to-z-guide.md)
- [API Reference](docs/api-reference.md)
- [Deployment & Migrations Guide](docs/deployment.md)
- [Environment Template](.env.example)

=======
# ShopSphere
>>>>>>> 094ca6f5aef37898821dfc8670beb5cfc61b8bce
