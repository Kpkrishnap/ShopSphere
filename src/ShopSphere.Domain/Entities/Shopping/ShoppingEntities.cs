using ShopSphere.Domain.Common;

namespace ShopSphere.Domain.Entities.Shopping;

public class Cart : AuditableEntity, IConcurrencyEntity
{
    public Guid UserId { get; set; }
    public Identity.User User { get; set; } = null!;

    public byte[] RowVersion { get; set; } = [];
    public ICollection<CartItem> Items { get; set; } = [];
}

public class CartItem : AuditableEntity
{
    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Catalog.Product Product { get; set; } = null!;

    public Guid? ProductVariantId { get; set; }
    public Catalog.ProductVariant? ProductVariant { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
}

public class Wishlist : AuditableEntity
{
    public Guid UserId { get; set; }
    public Identity.User User { get; set; } = null!;

    public ICollection<WishlistItem> Items { get; set; } = [];
}

public class WishlistItem : BaseEntity
{
    public Guid WishlistId { get; set; }
    public Wishlist Wishlist { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Catalog.Product Product { get; set; } = null!;

    public Guid? ProductVariantId { get; set; }
    public Catalog.ProductVariant? ProductVariant { get; set; }

    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
}

