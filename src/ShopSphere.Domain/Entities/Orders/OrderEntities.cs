using ShopSphere.Domain.Common;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Domain.Entities.Orders;

public class Order : FullAuditableEntity, IConcurrencyEntity
{
    public string OrderNumber { get; set; } = string.Empty;

    public Guid UserId { get; set; }
    public Identity.User User { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;
    public string Currency { get; set; } = "INR";
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal TotalAmount { get; set; }

    public string? CouponCode { get; set; }
    public string ShippingAddressJson { get; set; } = "{}";
    public string? BillingAddressJson { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public ICollection<OrderItem> Items { get; set; } = [];
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = [];
    public ICollection<Payments.Payment> Payments { get; set; } = [];
    public ICollection<Shipping.Shipment> Shipments { get; set; } = [];
    public ICollection<Returns.ReturnRequest> Returns { get; set; } = [];
    public ICollection<Promotions.CouponUsage> CouponUsages { get; set; } = [];
}

public class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Catalog.Product Product { get; set; } = null!;

    public Guid? ProductVariantId { get; set; }
    public Catalog.ProductVariant? ProductVariant { get; set; }

    public Guid? WarehouseId { get; set; }

    // Historical price & product snapshots (immutable after order placement)
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public string SkuSnapshot { get; set; } = string.Empty;
    public string? VariantSnapshot { get; set; }
    public string? ProductImageSnapshot { get; set; }

    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxRatePercent { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
}

public class OrderStatusHistory : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus? FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? ChangedBy { get; set; }
}

