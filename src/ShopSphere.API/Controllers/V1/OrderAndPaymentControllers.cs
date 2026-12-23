using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Orders;
using ShopSphere.Domain.Constants;
using ShopSphere.Domain.Enums;

namespace ShopSphere.API.Controllers.V1;

[Authorize]
[Route("api/v{version:apiVersion}/orders")]
public sealed class OrdersController(
    IOrderService orderService,
    IInvoiceGenerator invoiceGenerator) : BaseApiController
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> PlaceOrder([FromBody] PlaceOrderRequest request, CancellationToken ct)
        => CreatedResponse(await orderService.PlaceOrderAsync(CurrentUserId, request, ct), "Order placed successfully.");

    [HttpGet("my-orders")]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderSummaryDto>>>> GetMyOrders([FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await orderService.GetMyOrdersAsync(CurrentUserId, query, ct));

    [Authorize(Policy = PolicyNames.RequireOrderAccess)]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderSummaryDto>>>> GetAll([FromQuery] OrderStatus? status, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await orderService.GetAllOrdersAsync(status, query, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> GetById(Guid id, CancellationToken ct)
        => OkResponse(await orderService.GetOrderByIdAsync(id, CurrentUserId, IsPrivileged, ct));

    [HttpPut("{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> Cancel(Guid id, [FromBody] CancelOrderRequest request, CancellationToken ct)
        => OkResponse(await orderService.CancelOrderAsync(id, CurrentUserId, IsPrivileged, request, ct), "Order cancelled.");

    [Authorize(Policy = PolicyNames.RequireOrderAccess)]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<OrderDetailDto>>> UpdateStatus(Guid id, [FromBody] UpdateOrderStatusRequest request, CancellationToken ct)
        => OkResponse(await orderService.UpdateOrderStatusAsync(id, request, ct), "Order status updated.");

    /// <summary>Uses IActionResult to stream binary PDF invoice downloads.</summary>
    [HttpGet("{id:guid}/invoice")]
    [Produces("application/pdf")]
    public async Task<IActionResult> DownloadInvoice(Guid id, CancellationToken ct)
    {
        var order = await orderService.GetOrderByIdAsync(id, CurrentUserId, IsPrivileged, ct);
        var pdfBytes = await invoiceGenerator.GenerateOrderInvoicePdfAsync(id, ct);
        return FileDownload(pdfBytes, "application/pdf", $"Invoice-{order.OrderNumber}.pdf");
    }
}

[Authorize]
[Route("api/v{version:apiVersion}/payments")]
public sealed class PaymentsController(IOrderService orderService) : BaseApiController
{
    [HttpPost("initiate/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<InitiatePaymentResponse>>> Initiate(Guid orderId, [FromQuery] PaymentProvider provider = PaymentProvider.Mock, CancellationToken ct = default)
        => OkResponse(await orderService.InitiatePaymentAsync(orderId, CurrentUserId, provider, ct));

    [HttpPost("verify")]
    public async Task<ActionResult<ApiResponse<PaymentDto>>> Verify([FromBody] VerifyPaymentRequest request, CancellationToken ct)
        => OkResponse(await orderService.VerifyPaymentAsync(CurrentUserId, request, ct), "Payment verified.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<PaymentDto>>>> GetAll([FromQuery] PaymentStatus? status, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await orderService.GetPaymentsAsync(status, query, ct));
}

[Route("api/v{version:apiVersion}/webhooks")]
public sealed class WebhooksController(IOrderService orderService) : BaseApiController
{
    /// <summary>Uses IActionResult for raw webhook acknowledgement contract.</summary>
    [HttpPost("razorpay")]
    public async Task<IActionResult> RazorpayWebhook(CancellationToken ct)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(ct);
        var signature = Request.Headers["X-Razorpay-Signature"].FirstOrDefault() ?? string.Empty;
        var eventId = Request.Headers["X-Razorpay-Event-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        await orderService.ProcessWebhookAsync("Razorpay", eventId, "payment.event", payload, signature, ct);
        return Ok(new { received = true });
    }
}

[Route("api/v{version:apiVersion}/coupons")]
public sealed class CouponsController(IOrderService orderService) : BaseApiController
{
    [Authorize]
    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<ValidateCouponResponse>>> Validate([FromQuery] string code, [FromQuery] decimal subTotal, CancellationToken ct)
        => OkResponse(await orderService.ValidateCouponAsync(CurrentUserId, code, subTotal, ct));

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<CouponDto>>>> GetAll(CancellationToken ct)
        => OkResponse(await orderService.GetCouponsAsync(ct));

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CouponDto>>> Create([FromBody] UpsertCouponRequest request, CancellationToken ct)
        => CreatedResponse(await orderService.CreateCouponAsync(request, ct), "Coupon created.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<CouponDto>>> Update(Guid id, [FromBody] UpsertCouponRequest request, CancellationToken ct)
        => OkResponse(await orderService.UpdateCouponAsync(id, request, ct), "Coupon updated.");

    [Authorize(Policy = PolicyNames.RequireAdmin)]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(Guid id, CancellationToken ct)
    {
        await orderService.DeleteCouponAsync(id, ct);
        return OkResponse("Coupon deleted.");
    }
}

[Authorize(Policy = PolicyNames.RequireAdmin)]
[Route("api/v{version:apiVersion}/discounts")]
public sealed class DiscountsController(IOrderService orderService) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<DiscountDto>>>> GetAll(CancellationToken ct)
        => OkResponse(await orderService.GetDiscountsAsync(ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<DiscountDto>>> Create([FromBody] UpsertDiscountRequest request, CancellationToken ct)
        => CreatedResponse(await orderService.CreateDiscountAsync(request, ct), "Discount created.");

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<DiscountDto>>> Update(Guid id, [FromBody] UpsertDiscountRequest request, CancellationToken ct)
        => OkResponse(await orderService.UpdateDiscountAsync(id, request, ct), "Discount updated.");
}
