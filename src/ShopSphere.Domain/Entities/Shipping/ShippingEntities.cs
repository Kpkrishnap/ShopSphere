using ShopSphere.Domain.Common;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Domain.Entities.Shipping;

public class Shipment : AuditableEntity
{
    public Guid OrderId { get; set; }
    public Orders.Order Order { get; set; } = null!;

    public Guid WarehouseId { get; set; }
    public Inventory.Warehouse Warehouse { get; set; } = null!;

    public string TrackingNumber { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; } = ShipmentStatus.Pending;
    public decimal? ShippingCost { get; set; }
    public DateTimeOffset? EstimatedDeliveryDate { get; set; }
    public DateTimeOffset? ShippedAt { get; set; }
    public DateTimeOffset? DeliveredAt { get; set; }
    public string? Notes { get; set; }

    public ICollection<ShipmentTracking> TrackingEvents { get; set; } = [];
}

public class ShipmentTracking : BaseEntity
{
    public Guid ShipmentId { get; set; }
    public Shipment Shipment { get; set; } = null!;

    public ShipmentStatus Status { get; set; }
    public string Location { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTimeOffset EventTime { get; set; } = DateTimeOffset.UtcNow;
}

