using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopSphere.Domain.Entities.Inventory;
using ShopSphere.Domain.Entities.Shopping;

namespace ShopSphere.Infrastructure.Persistence.Configurations;

public class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("Warehouses");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Code).HasMaxLength(32).IsRequired();
        builder.Property(w => w.Name).HasMaxLength(150).IsRequired();
        builder.Property(w => w.AddressLine1).HasMaxLength(250).IsRequired();
        builder.Property(w => w.City).HasMaxLength(100).IsRequired();
        builder.Property(w => w.State).HasMaxLength(100).IsRequired();
        builder.Property(w => w.PostalCode).HasMaxLength(20).IsRequired();
        builder.Property(w => w.Country).HasMaxLength(100).IsRequired();
        builder.Property(w => w.ContactEmail).HasMaxLength(256);
        builder.Property(w => w.ContactPhone).HasMaxLength(30);

        builder.HasIndex(w => w.Code).IsUnique();
    }
}

public class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("Inventory", t =>
        {
            t.HasCheckConstraint("CK_Inventory_QuantityOnHand", "[QuantityOnHand] >= 0");
            t.HasCheckConstraint("CK_Inventory_QuantityReserved", "[QuantityReserved] >= 0 AND [QuantityReserved] <= [QuantityOnHand]");
        });
        builder.HasKey(i => i.Id);

        builder.Property(i => i.BinLocation).HasMaxLength(50);
        builder.Ignore(i => i.QuantityAvailable);

        builder.HasIndex(i => new { i.WarehouseId, i.ProductId, i.ProductVariantId })
            .IsUnique()
            .HasFilter("[ProductVariantId] IS NOT NULL");

        builder.HasIndex(i => new { i.WarehouseId, i.ProductId })
            .IsUnique()
            .HasFilter("[ProductVariantId] IS NULL");

        builder.HasOne(i => i.Warehouse)
            .WithMany(w => w.InventoryItems)
            .HasForeignKey(i => i.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Product)
            .WithMany(p => p.InventoryItems)
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.ProductVariant)
            .WithMany(v => v.InventoryItems)
            .HasForeignKey(i => i.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.ToTable("StockTransactions");
        builder.HasKey(st => st.Id);

        builder.Property(st => st.ReferenceType).HasMaxLength(50);
        builder.Property(st => st.ReferenceId).HasMaxLength(100);
        builder.Property(st => st.Notes).HasMaxLength(500);
        builder.Property(st => st.CreatedBy).HasMaxLength(128);

        builder.HasIndex(st => new { st.InventoryId, st.CreatedAt });

        builder.HasOne(st => st.Inventory)
            .WithMany(i => i.Transactions)
            .HasForeignKey(st => st.InventoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("Carts");
        builder.HasKey(c => c.Id);

        builder.HasIndex(c => c.UserId).IsUnique();

        builder.HasOne(c => c.User)
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.ToTable("CartItems", t =>
            t.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));
        builder.HasKey(ci => ci.Id);

        builder.HasIndex(ci => new { ci.CartId, ci.ProductId, ci.ProductVariantId })
            .IsUnique()
            .HasFilter("[ProductVariantId] IS NOT NULL");

        builder.HasIndex(ci => new { ci.CartId, ci.ProductId })
            .IsUnique()
            .HasFilter("[ProductVariantId] IS NULL");

        builder.HasOne(ci => ci.Cart)
            .WithMany(c => c.Items)
            .HasForeignKey(ci => ci.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ci => ci.Product)
            .WithMany()
            .HasForeignKey(ci => ci.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ci => ci.ProductVariant)
            .WithMany()
            .HasForeignKey(ci => ci.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class WishlistConfiguration : IEntityTypeConfiguration<Wishlist>
{
    public void Configure(EntityTypeBuilder<Wishlist> builder)
    {
        builder.ToTable("Wishlists");
        builder.HasKey(w => w.Id);

        builder.HasIndex(w => w.UserId).IsUnique();

        builder.HasOne(w => w.User)
            .WithMany()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("WishlistItems");
        builder.HasKey(wi => wi.Id);

        builder.HasIndex(wi => new { wi.WishlistId, wi.ProductId, wi.ProductVariantId })
            .IsUnique()
            .HasFilter("[ProductVariantId] IS NOT NULL");

        builder.HasIndex(wi => new { wi.WishlistId, wi.ProductId })
            .IsUnique()
            .HasFilter("[ProductVariantId] IS NULL");

        builder.HasOne(wi => wi.Wishlist)
            .WithMany(w => w.Items)
            .HasForeignKey(wi => wi.WishlistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(wi => wi.Product)
            .WithMany()
            .HasForeignKey(wi => wi.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(wi => wi.ProductVariant)
            .WithMany()
            .HasForeignKey(wi => wi.ProductVariantId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

