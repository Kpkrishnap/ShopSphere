using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Domain.Enums;
using ShopSphere.Infrastructure.Options;

namespace ShopSphere.Infrastructure.Payments;

/// <summary>
/// Abstract base class implementing the Template Method pattern across payment providers.
/// Centralizes validation, constant-time HMAC comparison, and structured logging.
/// </summary>
public abstract class PaymentGatewayBase(ILogger logger) : IPaymentGateway
{
    public abstract PaymentProvider Provider { get; }

    public async Task<PaymentOrderResult> CreatePaymentOrderAsync(
        PaymentOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(request), "Payment amount must be greater than zero.");

        if (string.IsNullOrWhiteSpace(request.OrderNumber))
            throw new ArgumentException("Order number is required for payment creation.", nameof(request));

        logger.LogInformation("Creating {Provider} payment order for {OrderNumber} ({Currency} {Amount:N2})",
            Provider, request.OrderNumber, request.Currency, request.Amount);

        return await CreateGatewayOrderCoreAsync(request, cancellationToken);
    }

    public abstract bool VerifyPaymentSignature(PaymentVerificationRequest request);
    public abstract bool VerifyWebhookSignature(string payload, string signature);

    public async Task<RefundResult> RefundPaymentAsync(
        string gatewayPaymentId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(gatewayPaymentId))
            return new RefundResult(false, string.Empty, "Gateway payment reference is missing.");
        if (amount <= 0m)
            return new RefundResult(false, string.Empty, "Refund amount must be greater than zero.");

        logger.LogInformation("Initiating {Provider} refund for {PaymentId} ({Currency} {Amount:N2})",
            Provider, gatewayPaymentId, currency, amount);

        return await RefundGatewayPaymentCoreAsync(gatewayPaymentId, amount, currency, cancellationToken);
    }

    protected abstract Task<PaymentOrderResult> CreateGatewayOrderCoreAsync(
        PaymentOrderRequest request,
        CancellationToken cancellationToken);

    protected abstract Task<RefundResult> RefundGatewayPaymentCoreAsync(
        string gatewayPaymentId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken);

    protected static bool FixedTimeEqualsHex(string computedHex, string providedHex)
    {
        if (string.IsNullOrWhiteSpace(computedHex) || string.IsNullOrWhiteSpace(providedHex))
            return false;

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(computedHex.ToLowerInvariant()),
            Encoding.UTF8.GetBytes(providedHex.ToLowerInvariant()));
    }

    protected static string ComputeHmacSha256(string payload, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))).ToLowerInvariant();
    }
}

public sealed class MockPaymentGateway(ILogger<MockPaymentGateway> logger) : PaymentGatewayBase(logger)
{
    public override PaymentProvider Provider => PaymentProvider.Mock;

    protected override Task<PaymentOrderResult> CreateGatewayOrderCoreAsync(
        PaymentOrderRequest request,
        CancellationToken cancellationToken)
    {
        var gatewayOrderId = $"mock_order_{request.OrderNumber}_{Guid.NewGuid():N}"[..32];
        return Task.FromResult(new PaymentOrderResult(
            PaymentProvider.Mock,
            gatewayOrderId,
            "mock_pk_test_shopsphere",
            request.Amount,
            request.Currency));
    }

    public override bool VerifyPaymentSignature(PaymentVerificationRequest request)
        => !string.IsNullOrWhiteSpace(request.GatewayOrderId)
           && !string.IsNullOrWhiteSpace(request.GatewayPaymentId)
           && FixedTimeEqualsHex(ComputeMockSignature(request.GatewayOrderId, request.GatewayPaymentId), request.Signature);

    public override bool VerifyWebhookSignature(string payload, string signature)
        => FixedTimeEqualsHex("mock_webhook_verified", signature);

    protected override Task<RefundResult> RefundGatewayPaymentCoreAsync(
        string gatewayPaymentId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken)
    {
        var refundRef = $"mock_rfnd_{Guid.NewGuid():N}"[..24];
        return Task.FromResult(new RefundResult(true, refundRef));
    }

    public static string ComputeMockSignature(string orderId, string paymentId)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{orderId}|{paymentId}|shopsphere-mock"));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

public sealed class RazorpayPaymentGateway(
    HttpClient httpClient,
    IOptions<RazorpayOptions> options,
    ILogger<RazorpayPaymentGateway> logger) : PaymentGatewayBase(logger)
{
    private readonly RazorpayOptions _options = options.Value;
    public override PaymentProvider Provider => PaymentProvider.Razorpay;

    protected override async Task<PaymentOrderResult> CreateGatewayOrderCoreAsync(
        PaymentOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.KeyId) || string.IsNullOrWhiteSpace(_options.KeySecret))
            throw new InvalidOperationException("Razorpay credentials are not configured.");

        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.KeyId}:{_options.KeySecret}"));
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(new
        {
            amount = (long)Math.Round(request.Amount * 100m),
            currency = request.Currency,
            receipt = request.OrderNumber,
            notes = new { orderId = request.OrderId.ToString() }
        }), Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Razorpay order creation failed ({Status}): {Body}", response.StatusCode, body);
            throw new InvalidOperationException("Failed to create payment order with Razorpay.");
        }

        using var doc = JsonDocument.Parse(body);
        var gatewayOrderId = doc.RootElement.GetProperty("id").GetString()
                             ?? throw new InvalidOperationException("Razorpay response did not contain an order id.");

        return new PaymentOrderResult(PaymentProvider.Razorpay, gatewayOrderId, _options.KeyId, request.Amount, request.Currency);
    }

    public override bool VerifyPaymentSignature(PaymentVerificationRequest request)
    {
        if (string.IsNullOrWhiteSpace(_options.KeySecret))
            return false;

        var computed = ComputeHmacSha256($"{request.GatewayOrderId}|{request.GatewayPaymentId}", _options.KeySecret);
        return FixedTimeEqualsHex(computed, request.Signature);
    }

    public override bool VerifyWebhookSignature(string payload, string signature)
    {
        if (string.IsNullOrWhiteSpace(_options.WebhookSecret))
            return false;

        return FixedTimeEqualsHex(ComputeHmacSha256(payload, _options.WebhookSecret), signature);
    }

    protected override async Task<RefundResult> RefundGatewayPaymentCoreAsync(
        string gatewayPaymentId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken)
    {
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.KeyId}:{_options.KeySecret}"));
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"https://api.razorpay.com/v1/payments/{gatewayPaymentId}/refund");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(new
        {
            amount = (long)Math.Round(amount * 100m)
        }), Encoding.UTF8, "application/json");

        var response = await httpClient.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Razorpay refund failed ({Status}): {Body}", response.StatusCode, body);
            return new RefundResult(false, string.Empty, "Razorpay refund request failed.");
        }

        using var doc = JsonDocument.Parse(body);
        return new RefundResult(true, doc.RootElement.GetProperty("id").GetString() ?? string.Empty);
    }
}

/// <summary>
/// Factory resolving the appropriate payment provider strategy via DI.
/// </summary>
public sealed class PaymentGatewayFactory(IEnumerable<IPaymentGateway> gateways)
{
    public IPaymentGateway Resolve(PaymentProvider provider)
        => gateways.FirstOrDefault(g => g.Provider == provider)
           ?? gateways.FirstOrDefault(g => g.Provider == PaymentProvider.Mock)
           ?? throw new InvalidOperationException($"No payment gateway registered for '{provider}'.");
}
