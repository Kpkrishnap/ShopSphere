using ShopSphere.Domain.Entities.Identity;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Application.Common.Interfaces;

public interface ITokenService
{
    (string AccessToken, DateTimeOffset ExpiresAt) GenerateAccessToken(User user, IEnumerable<string> roles);
    string GenerateRefreshToken();
    string HashToken(string rawToken);
}

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}

public interface IEmailService
{
    Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default);
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? absoluteExpiration = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}

public sealed record PaymentOrderRequest(Guid OrderId, string OrderNumber, decimal Amount, string Currency, string CustomerEmail, string CustomerName);
public sealed record PaymentOrderResult(PaymentProvider Provider, string GatewayOrderId, string PublicKey, decimal Amount, string Currency);
public sealed record PaymentVerificationRequest(string GatewayOrderId, string GatewayPaymentId, string Signature);
public sealed record RefundResult(bool Success, string RefundReference, string? ErrorMessage = null);

public interface IPaymentGateway
{
    PaymentProvider Provider { get; }
    Task<PaymentOrderResult> CreatePaymentOrderAsync(PaymentOrderRequest request, CancellationToken cancellationToken = default);
    bool VerifyPaymentSignature(PaymentVerificationRequest request);
    bool VerifyWebhookSignature(string payload, string signature);
    Task<RefundResult> RefundPaymentAsync(string gatewayPaymentId, decimal amount, string currency, CancellationToken cancellationToken = default);
}

public interface IInvoiceGenerator
{
    Task<byte[]> GenerateOrderInvoicePdfAsync(Guid orderId, CancellationToken cancellationToken = default);
}

public interface IFileStorageService
{
    Task<string> UploadAsync(Stream content, string fileName, string contentType, string folder, CancellationToken cancellationToken = default);
    Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default);
}

public interface IOrderNotifier
{
    Task NotifyOrderStatusChangedAsync(Guid userId, Guid orderId, string orderNumber, OrderStatus status, CancellationToken cancellationToken = default);
    Task NotifyLowStockAsync(Guid warehouseId, Guid productId, string sku, int quantityAvailable, int reorderLevel, CancellationToken cancellationToken = default);
}

public interface IAuditLogService
{
    Task LogAsync(string action, string entityName, string? entityId = null, object? metadata = null, string? ipAddress = null, CancellationToken cancellationToken = default);
}

