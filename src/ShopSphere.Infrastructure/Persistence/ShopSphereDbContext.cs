using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ShopSphere.Domain.Common;
using ShopSphere.Domain.Entities.Auditing;
using ShopSphere.Domain.Entities.Catalog;
using ShopSphere.Domain.Entities.Customers;
using ShopSphere.Domain.Entities.Identity;
using ShopSphere.Domain.Entities.Inventory;
using ShopSphere.Domain.Entities.Orders;
using ShopSphere.Domain.Entities.Payments;
using ShopSphere.Domain.Entities.Promotions;
using ShopSphere.Domain.Entities.Returns;
using ShopSphere.Domain.Entities.Shipping;
using ShopSphere.Domain.Entities.Shopping;

namespace ShopSphere.Infrastructure.Persistence;

public class ShopSphereDbContext(DbContextOptions<ShopSphereDbContext> options) : DbContext(options)
{
    // Authentication
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    // Customers
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<Address> Addresses => Set<Address>();

    // Products
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();

    // Inventory
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();

    // Shopping
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Wishlist> Wishlists => Set<Wishlist>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();

    // Orders
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();

    // Payments
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();

    // Promotions
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Discount> Discounts => Set<Discount>();
    public DbSet<CouponUsage> CouponUsage => Set<CouponUsage>();

    // Shipping
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentTracking> ShipmentTracking => Set<ShipmentTracking>();

    // Returns
    public DbSet<ReturnRequest> Returns => Set<ReturnRequest>();
    public DbSet<ReturnItem> ReturnItems => Set<ReturnItem>();

    // Auditing
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
        configurationBuilder.Properties<decimal?>().HavePrecision(18, 2);
        base.ConfigureConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShopSphereDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var clrType = entityType.ClrType;

            if (typeof(BaseEntity).IsAssignableFrom(clrType))
            {
                // Client-generated Guid primary keys must never be inferred as store-generated,
                // otherwise EF Core marks newly attached child entities as Modified (causing 409 DbUpdateConcurrencyException).
                modelBuilder.Entity(clrType)
                    .Property(nameof(BaseEntity.Id))
                    .ValueGeneratedNever();
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(clrType))
            {
                var parameter = Expression.Parameter(clrType, "e");
                var property = Expression.Property(parameter, nameof(ISoftDeletable.IsDeleted));
                var filter = Expression.Lambda(Expression.Equal(property, Expression.Constant(false)), parameter);
                entityType.SetQueryFilter(filter);
                modelBuilder.Entity(clrType).Property<string?>(nameof(ISoftDeletable.DeletedBy)).HasMaxLength(128);
            }

            if (typeof(IConcurrencyEntity).IsAssignableFrom(clrType))
            {
                modelBuilder.Entity(clrType)
                    .Property<byte[]>(nameof(IConcurrencyEntity.RowVersion))
                    .IsRowVersion()
                    .IsConcurrencyToken();
            }

            if (typeof(IAuditableEntity).IsAssignableFrom(clrType))
            {
                modelBuilder.Entity(clrType).Property<string?>(nameof(IAuditableEntity.CreatedBy)).HasMaxLength(128);
                modelBuilder.Entity(clrType).Property<string?>(nameof(IAuditableEntity.UpdatedBy)).HasMaxLength(128);
            }
        }

        // Align dependent entity query filters with soft-deletable principals to eliminate EF Core warnings
        modelBuilder.Entity<CustomerProfile>().HasQueryFilter(e => !e.User.IsDeleted);
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(e => !e.User.IsDeleted);
        modelBuilder.Entity<UserRole>().HasQueryFilter(e => !e.User.IsDeleted);
        modelBuilder.Entity<Cart>().HasQueryFilter(e => !e.User.IsDeleted);
        modelBuilder.Entity<CartItem>().HasQueryFilter(e => !e.Product.IsDeleted);
        modelBuilder.Entity<Wishlist>().HasQueryFilter(e => !e.User.IsDeleted);
        modelBuilder.Entity<WishlistItem>().HasQueryFilter(e => !e.Product.IsDeleted);
        modelBuilder.Entity<ProductImage>().HasQueryFilter(e => !e.Product.IsDeleted);
        modelBuilder.Entity<InventoryItem>().HasQueryFilter(e => !e.Product.IsDeleted);
        modelBuilder.Entity<OrderItem>().HasQueryFilter(e => !e.Order.IsDeleted);
        modelBuilder.Entity<OrderStatusHistory>().HasQueryFilter(e => !e.Order.IsDeleted);
        modelBuilder.Entity<Payment>().HasQueryFilter(e => !e.Order.IsDeleted);
        modelBuilder.Entity<CouponUsage>().HasQueryFilter(e => !e.Coupon.IsDeleted);
        modelBuilder.Entity<ReturnRequest>().HasQueryFilter(e => !e.Order.IsDeleted);
        modelBuilder.Entity<ReturnItem>().HasQueryFilter(e => !e.OrderItem.Order.IsDeleted);
        modelBuilder.Entity<Shipment>().HasQueryFilter(e => !e.Order.IsDeleted);
        modelBuilder.Entity<ShipmentTracking>().HasQueryFilter(e => !e.Shipment.Order.IsDeleted);
        modelBuilder.Entity<StockTransaction>().HasQueryFilter(e => !e.Inventory.Product.IsDeleted);
        modelBuilder.Entity<PaymentTransaction>().HasQueryFilter(e => !e.Payment.Order.IsDeleted);
    }
}
