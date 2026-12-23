namespace ShopSphere.Domain.Enums;

public enum AddressType
{
    Shipping = 1,
    Billing = 2,
    Both = 3
}

public enum Gender
{
    Unspecified = 0,
    Male = 1,
    Female = 2,
    Other = 3
}

public enum OrderStatus
{
    PendingPayment = 1,
    Confirmed = 2,
    Processing = 3,
    Packed = 4,
    Shipped = 5,
    OutForDelivery = 6,
    Delivered = 7,
    Cancelled = 8,
    ReturnRequested = 9,
    Returned = 10,
    Refunded = 11
}

public enum PaymentStatus
{
    Pending = 1,
    Authorized = 2,
    Captured = 3,
    Failed = 4,
    PartiallyRefunded = 5,
    Refunded = 6,
    Cancelled = 7
}

public enum PaymentProvider
{
    Razorpay = 1,
    Mock = 2
}

public enum PaymentTransactionType
{
    OrderCreation = 1,
    Capture = 2,
    Failure = 3,
    Refund = 4,
    Webhook = 5
}

public enum StockTransactionType
{
    Inbound = 1,
    Outbound = 2,
    Reserve = 3,
    Release = 4,
    Adjustment = 5,
    TransferIn = 6,
    TransferOut = 7,
    ReturnRestock = 8,
    Damaged = 9
}

public enum DiscountType
{
    Percentage = 1,
    FixedAmount = 2
}

public enum ReviewStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3
}

public enum ShipmentStatus
{
    Pending = 1,
    LabelCreated = 2,
    PickedUp = 3,
    InTransit = 4,
    OutForDelivery = 5,
    Delivered = 6,
    FailedDelivery = 7,
    ReturnedToOrigin = 8
}

public enum ReturnStatus
{
    Requested = 1,
    Approved = 2,
    Rejected = 3,
    PickupScheduled = 4,
    Received = 5,
    Inspected = 6,
    RefundInitiated = 7,
    Refunded = 8,
    Closed = 9
}

public enum ReturnItemCondition
{
    Unopened = 1,
    Good = 2,
    Damaged = 3,
    Defective = 4,
    MissingParts = 5
}

