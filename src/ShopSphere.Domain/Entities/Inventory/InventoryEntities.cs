using ShopSphere.Domain.Common;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Domain.Entities.Inventory;

public class Warehouse : FullAuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AddressLine1 { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = "India";
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<InventoryItem> InventoryItems { get; set; } = [];
    public ICollection<Shipping.Shipment> Shipments { get; set; } = [];
}

public class InventoryItem : AuditableEntity, IConcurrencyEntity
{
    public Guid WarehouseId { get; set; }
    public Warehouse Warehouse { get; set; } = null!;

    public Guid ProductId { get; set; }
    public Catalog.Product Product { get; set; } = null!;

    public Guid? ProductVariantId { get; set; }
    public Catalog.ProductVariant? ProductVariant { get; set; }

    public int QuantityOnHand { get; set; }
    public int QuantityReserved { get; set; }
    public int ReorderLevel { get; set; } = 10;
    public string? BinLocation { get; set; }

    public int QuantityAvailable => QuantityOnHand - QuantityReserved;

    public byte[] RowVersion { get; set; } = [];

    public ICollection<StockTransaction> Transactions { get; set; } = [];
}

public class StockTransaction : BaseEntity
{
    public Guid InventoryId { get; set; }
    public InventoryItem Inventory { get; set; } = null!;

    public StockTransactionType TransactionType { get; set; }
    public int QuantityChange { get; set; }
    public int QuantityBefore { get; set; }
    public int QuantityAfter { get; set; }
    public string? ReferenceType { get; set; }
    public string? ReferenceId { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? CreatedBy { get; set; }
}

