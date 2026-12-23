# ShopSphere Deployment & Operations Guide

## 1. Local Development (Zero Docker Required)

### Prerequisites
- .NET 8 Runtime / .NET 8+ SDK (`dotnet --info`)
- SQL Server LocalDB (`sqllocaldb start MSSQLLocalDB`)
- Node.js 20+ & npm
- Optional: `dotnet tool install --global dotnet-ef --version 8.*`

### Database Migration Commands
```powershell
# Generate initial migration (run from d:\ShopSphere)
dotnet ef migrations add InitialCreate `
  --project src/ShopSphere.Infrastructure `
  --startup-project src/ShopSphere.API `
  --output-dir Persistence/Migrations

# Apply migrations to LocalDB / SQL Server
dotnet ef database update `
  --project src/ShopSphere.Infrastructure `
  --startup-project src/ShopSphere.API

# Generate idempotent SQL script for production DBA review
dotnet ef migrations script --idempotent `
  --project src/ShopSphere.Infrastructure `
  --startup-project src/ShopSphere.API `
  --output docs/migrations-idempotent.sql
```

> **Note:** With `Database:AutoMigrateOnStartup: true` in `appsettings.Development.json`, the API automatically applies migrations and runs `DevelopmentSeeder` (54 products, 14 categories, 12 brands, 3 warehouses, inventory, coupons, orders, and reviews) on startup.

### Development-Only Seed Accounts
**Never enable sample seeding in Production.**
| Role | Email | Password |
|---|---|---|
| SuperAdmin / Admin | `superadmin@shopsphere.local` | `SuperAdmin@123!` |
| Admin | `admin@shopsphere.local` | `Admin@123!` |
| Manager (Inventory/Order/Delivery) | `manager@shopsphere.local` | `Manager@123!` |
| Customer | `priya.sharma@example.com` | `Customer@123!` |
| Customer | `rahul.verma@example.com` | `Customer@123!` |
| Customer | `ananya.patel@example.com` | `Customer@123!` |

### Secrets Management (Local)
```powershell
dotnet user-secrets --project src/ShopSphere.API set "Jwt:SecretKey" "<64-char-random-secret>"
dotnet user-secrets --project src/ShopSphere.API set "Razorpay:KeyId" "<rzp_test_...>"
dotnet user-secrets --project src/ShopSphere.API set "Razorpay:KeySecret" "<secret>"
dotnet user-secrets --project src/ShopSphere.API set "Razorpay:WebhookSecret" "<webhook_secret>"
dotnet user-secrets --project src/ShopSphere.API set "Smtp:Password" "<smtp-password>"
```

## 2. Docker Compose Stack
```bash
export SQL_SA_PASSWORD="YourStrongPassword!123"
export JWT_SECRET_KEY="$(openssl rand -base64 48)"
docker compose up --build -d
```
- Storefront UI: `http://localhost:4200`
- API Swagger / Health: `http://localhost:8080/health/ready`
- Hangfire Dashboard: `http://localhost:8080/hangfire`

## 3. Azure Deployment Blueprint
- **API:** Azure App Service (Linux container or .NET 8 runtime) with Managed Identity → Azure Key Vault for `ConnectionStrings__DefaultConnection`, `Jwt__SecretKey`, `Razorpay__*`, `Smtp__*`.
- **Database:** Azure SQL Database (Standard S1+ for production) with automated backups and geo-replication.
- **Caching:** Azure Cache for Redis (`Redis__Enabled=true`).
- **Frontend:** Azure Static Web Apps or App Service serving the Angular production bundle (`dist/shopsphere-ui/browser`).
- **Observability:** Serilog console/file sinks + Azure Application Insights / Log Analytics.

