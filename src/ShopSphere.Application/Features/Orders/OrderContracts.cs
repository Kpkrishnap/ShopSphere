using ShopSphere.Application.Common.Models;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Application.Features.Orders;

public sealed record PlaceOrderRequest(
    Guid ShippingAddressId,
    Guid? BillingAddressId,
    string? CouponCode,
    string? Notes,
    PaymentProvider PaymentProvider = PaymentProvider.Mock);

public sealed record CancelOrderRequest(string Reason);
public sealed record UpdateOrderStatusRequest(OrderStatus Status, string? Notes);

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    Guid? ProductVariantId,
    string ProductName,
    string Sku,
    string? VariantName,
    string? ImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal TaxRatePercent,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record OrderStatusHistoryDto(
    OrderStatus? FromStatus,
    OrderStatus ToStatus,
    string? Notes,
    DateTimeOffset ChangedAt,
    string? ChangedBy);

public sealed record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    Guid UserId,
    string CustomerName,
    string CustomerEmail,
    OrderStatus Status,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingFee,
    decimal TotalAmount,
    int ItemCount,
    DateTimeOffset CreatedAt);

public sealed record OrderDetailDto(
    Guid Id,
    string OrderNumber,
    Guid UserId,
    string CustomerName,
    string CustomerEmail,
    OrderStatus Status,
    string Currency,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingFee,
    decimal TotalAmount,
    string? CouponCode,
    string ShippingAddressJson,
    string? Notes,
    string? CancellationReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory,
    string? LatestPaymentStatus,
    string? TrackingNumber);

public sealed record InitiatePaymentResponse(
    Guid PaymentId,
    Guid OrderId,
    string OrderNumber,
    PaymentProvider Provider,
    string GatewayOrderId,
    string PublicKey,
    decimal Amount,
    string Currency);

public sealed record VerifyPaymentRequest(
    Guid PaymentId,
    string GatewayOrderId,
    string GatewayPaymentId,
    string Signature);

public sealed record PaymentDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    PaymentProvider Provider,
    PaymentStatus Status,
    string? GatewayOrderId,
    string? GatewayPaymentId,
    decimal Amount,
    decimal RefundedAmount,
    string Currency,
    bool SignatureVerified,
    DateTimeOffset? PaidAt,
    DateTimeOffset CreatedAt);

public sealed record CouponDto(
    Guid Id,
    string Code,
    string Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal MinimumOrderAmount,
    decimal? MaximumDiscountAmount,
    int? MaxUsageTotal,
    int MaxUsagePerUser,
    int UsedCount,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidTo,
    bool IsActive);

public sealed record UpsertCouponRequest(
    string Code,
    string Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal MinimumOrderAmount,
    decimal? MaximumDiscountAmount,
    int? MaxUsageTotal,
    int MaxUsagePerUser,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidTo,
    bool IsActive = true);

public sealed record ValidateCouponResponse(bool IsValid, string Code, decimal DiscountAmount, string Message);

public sealed record DiscountDto(
    Guid Id,
    string Name,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    bool IsActive);

public sealed record UpsertDiscountRequest(
    string Name,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    bool IsActive = true);

public interface IOrderService
{
    Task<OrderDetailDto> PlaceOrderAsync(Guid userId, PlaceOrderRequest request, CancellationToken ct = default);
    Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(Guid userId, PaginationQuery query, CancellationToken ct = default);
    Task<PagedResult<OrderSummaryDto>> GetAllOrdersAsync(OrderStatus? status, PaginationQuery query, CancellationToken ct = default);
    Task<OrderDetailDto> GetOrderByIdAsync(Guid orderId, Guid requestingUserId, bool isPrivileged, CancellationToken ct = default);
    Task<OrderDetailDto> CancelOrderAsync(Guid orderId, Guid requestingUserId, bool isPrivileged, CancelOrderRequest request, CancellationToken ct = default);
    Task<OrderDetailDto> UpdateOrderStatusAsync(Guid orderId, UpdateOrderStatusRequest request, CancellationToken ct = default);

    Task<InitiatePaymentResponse> InitiatePaymentAsync(Guid orderId, Guid userId, PaymentProvider provider, CancellationToken ct = default);
    Task<PaymentDto> VerifyPaymentAsync(Guid userId, VerifyPaymentRequest request, CancellationToken ct = default);
    Task ProcessWebhookAsync(string provider, string eventId, string eventType, string payload, string signature, CancellationToken ct = default);
    Task<PagedResult<PaymentDto>> GetPaymentsAsync(PaymentStatus? status, PaginationQuery query, CancellationToken ct = default);

    Task<ValidateCouponResponse> ValidateCouponAsync(Guid userId, string code, decimal subTotal, CancellationToken ct = default);
    Task<IReadOnlyList<CouponDto>> GetCouponsAsync(CancellationToken ct = default);
    Task<CouponDto> CreateCouponAsync(UpsertCouponRequest request, CancellationToken ct = default);
    Task<CouponDto> UpdateCouponAsync(Guid id, UpsertCouponRequest request, CancellationToken ct = default);
    Task DeleteCouponAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<DiscountDto>> GetDiscountsAsync(CancellationToken ct = default);
    Task<DiscountDto> CreateDiscountAsync(UpsertDiscountRequest request, CancellationToken ct = default);
    Task<DiscountDto> UpdateDiscountAsync(Guid id, UpsertDiscountRequest request, CancellationToken ct = default);
}

