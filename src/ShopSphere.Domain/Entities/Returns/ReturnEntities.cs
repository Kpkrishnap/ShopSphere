using ShopSphere.Domain.Common;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Domain.Entities.Returns;

public class ReturnRequest : AuditableEntity
{
    public string ReturnNumber { get; set; } = string.Empty;

    public Guid OrderId { get; set; }
    public Orders.Order Order { get; set; } = null!;

    public Guid UserId { get; set; }
    public Identity.User User { get; set; } = null!;

    public ReturnStatus Status { get; set; } = ReturnStatus.Requested;
    public string Reason { get; set; } = string.Empty;
    public string? CustomerNotes { get; set; }
    public string? AdminNotes { get; set; }
    public decimal RequestedRefundAmount { get; set; }
    public decimal? ApprovedRefundAmount { get; set; }
    public string? RefundReference { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }

    public ICollection<ReturnItem> Items { get; set; } = [];
}

public class ReturnItem : BaseEntity
{
    public Guid ReturnId { get; set; }
    public ReturnRequest Return { get; set; } = null!;

    public Guid OrderItemId { get; set; }
    public Orders.OrderItem OrderItem { get; set; } = null!;

    public int Quantity { get; set; }
    public ReturnItemCondition Condition { get; set; } = ReturnItemCondition.Unopened;
    public decimal RefundAmount { get; set; }
    public bool RestockApproved { get; set; }
    public string? InspectionNotes { get; set; }
}

