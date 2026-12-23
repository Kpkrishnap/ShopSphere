using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Orders;
using ShopSphere.Domain.Entities.Inventory;
using ShopSphere.Domain.Entities.Orders;
using ShopSphere.Domain.Entities.Payments;
using ShopSphere.Domain.Entities.Promotions;
using ShopSphere.Domain.Enums;
using ShopSphere.Domain.Strategies;
using ShopSphere.Domain.ValueObjects;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class OrderService(
    ShopSphereDbContext dbContext,
    IEnumerable<IPaymentGateway> paymentGateways,
    IOrderNotifier orderNotifier,
    IEmailService emailService,
    IDateTimeProvider dateTimeProvider,
    ILogger<OrderService> logger) : IOrderService
{
    public async Task<OrderDetailDto> PlaceOrderAsync(Guid userId, PlaceOrderRequest request, CancellationToken ct = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();
        Order? placedOrder = null;

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
            try
            {
                var cart = await dbContext.Carts
                    .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Images)
                    .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Discount)
                    .Include(c => c.Items).ThenInclude(i => i.ProductVariant)
                    .FirstOrDefaultAsync(c => c.UserId == userId, ct);

                if (cart is null || cart.Items.Count == 0)
                    throw new BadRequestException("Your shopping cart is empty.");

                var shippingAddress = await dbContext.Addresses
                    .FirstOrDefaultAsync(a => a.Id == request.ShippingAddressId && a.UserId == userId, ct)
                    ?? throw new NotFoundException("ShippingAddress", request.ShippingAddressId);

                var billingAddress = request.BillingAddressId.HasValue
                    ? await dbContext.Addresses.FirstOrDefaultAsync(a => a.Id == request.BillingAddressId.Value && a.UserId == userId, ct)
                    : shippingAddress;

                var now = dateTimeProvider.UtcNow;
                var orderNumber = $"SS-{now:yyyyMMdd}-{RandomNumberGenerator.GetInt32(10000, 99999)}";
                var order = new Order
                {
                    OrderNumber = orderNumber,
                    UserId = userId,
                    Status = OrderStatus.PendingPayment,
                    Currency = "INR",
                    ShippingAddressJson = SerializeAddress(shippingAddress),
                    BillingAddressJson = SerializeAddress(billingAddress ?? shippingAddress),
                    Notes = request.Notes?.Trim()
                };

                decimal subTotal = 0;
                decimal taxTotal = 0;

                foreach (var cartItem in cart.Items)
                {
                    // Reserve inventory with optimistic concurrency protection
                    var inventory = await dbContext.Inventory
                        .Where(i => i.ProductId == cartItem.ProductId
                                    && i.ProductVariantId == cartItem.ProductVariantId
                                    && (i.QuantityOnHand - i.QuantityReserved) >= cartItem.Quantity)
                        .OrderByDescending(i => i.QuantityOnHand - i.QuantityReserved)
                        .FirstOrDefaultAsync(ct)
                        ?? throw new ConflictException($"Insufficient stock for '{cartItem.Product.Name}'.");

                    var beforeAvailable = inventory.QuantityOnHand - inventory.QuantityReserved;
                    inventory.QuantityReserved += cartItem.Quantity;
                    var afterAvailable = inventory.QuantityOnHand - inventory.QuantityReserved;

                    dbContext.StockTransactions.Add(new StockTransaction
                    {
                        InventoryId = inventory.Id,
                        TransactionType = StockTransactionType.Reserve,
                        QuantityChange = -cartItem.Quantity,
                        QuantityBefore = beforeAvailable,
                        QuantityAfter = afterAvailable,
                        ReferenceType = "Order",
                        ReferenceId = orderNumber,
                        Notes = $"Reserved for order {orderNumber}",
                        CreatedBy = userId.ToString()
                    });

                    if (afterAvailable <= inventory.ReorderLevel)
                    {
                        await orderNotifier.NotifyLowStockAsync(
                            inventory.WarehouseId,
                            inventory.ProductId,
                            cartItem.ProductVariant?.Sku ?? cartItem.Product.Sku,
                            afterAvailable,
                            inventory.ReorderLevel,
                            ct);
                    }

                    var unitPrice = CatalogService.CalculateEffectivePrice(cartItem.Product, now)
                                    + (cartItem.ProductVariant?.PriceAdjustment ?? 0);
                    var lineSub = unitPrice * cartItem.Quantity;
                    var lineTax = Math.Round(lineSub * (cartItem.Product.TaxRatePercent / 100m), 2);
                    subTotal += lineSub;
                    taxTotal += lineTax;

                    order.Items.Add(new OrderItem
                    {
                        ProductId = cartItem.ProductId,
                        ProductVariantId = cartItem.ProductVariantId,
                        WarehouseId = inventory.WarehouseId,
                        ProductNameSnapshot = cartItem.Product.Name,
                        SkuSnapshot = cartItem.ProductVariant?.Sku ?? cartItem.Product.Sku,
                        VariantSnapshot = cartItem.ProductVariant?.Name,
                        ProductImageSnapshot = cartItem.Product.Images.OrderByDescending(img => img.IsPrimary).FirstOrDefault()?.ImageUrl,
                        Quantity = cartItem.Quantity,
                        UnitPrice = unitPrice,
                        TaxRatePercent = cartItem.Product.TaxRatePercent,
                        TaxAmount = lineTax,
                        LineTotal = lineSub + lineTax
                    });
                }

                decimal discountAmount = 0;
                Coupon? appliedCoupon = null;
                if (!string.IsNullOrWhiteSpace(request.CouponCode))
                {
                    var normalizedCode = request.CouponCode.Trim().ToUpperInvariant();
                    appliedCoupon = await dbContext.Coupons.FirstOrDefaultAsync(c => c.Code == normalizedCode, ct)
                        ?? throw new BadRequestException($"Coupon '{normalizedCode}' does not exist.");

                    var validation = await EvaluateCouponAsync(userId, appliedCoupon, subTotal, now, ct);
                    if (!validation.IsValid)
                        throw new BadRequestException(validation.Message);

                    discountAmount = validation.DiscountAmount;
                    appliedCoupon.UsedCount++;
                    order.CouponCode = appliedCoupon.Code;
                }

                var shippingFee = subTotal - discountAmount >= 999 ? 0m : 79m;
                order.SubTotal = subTotal;
                order.DiscountAmount = discountAmount;
                order.TaxAmount = taxTotal;
                order.ShippingFee = shippingFee;
                order.TotalAmount = Math.Max(0, subTotal - discountAmount + taxTotal + shippingFee);
                order.StatusHistory.Add(new OrderStatusHistory
                {
                    ToStatus = OrderStatus.PendingPayment,
                    Notes = "Order placed; awaiting payment confirmation.",
                    ChangedAt = now,
                    ChangedBy = userId.ToString()
                });

                dbContext.Orders.Add(order);
                if (appliedCoupon is not null)
                {
                    dbContext.CouponUsage.Add(new CouponUsage
                    {
                        CouponId = appliedCoupon.Id,
                        UserId = userId,
                        Order = order,
                        DiscountApplied = discountAmount,
                        UsedAt = now
                    });
                }

                dbContext.CartItems.RemoveRange(cart.Items);
                await dbContext.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                placedOrder = order;
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        });

        return await GetOrderByIdAsync(placedOrder!.Id, userId, isPrivileged: false, ct);
    }

    public async Task<PagedResult<OrderSummaryDto>> GetMyOrdersAsync(Guid userId, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt);

        return await PaginateOrdersAsync(q, query, ct);
    }

    public async Task<PagedResult<OrderSummaryDto>> GetAllOrdersAsync(OrderStatus? status, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .AsQueryable();

        if (status.HasValue) q = q.Where(o => o.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(o => o.OrderNumber.Contains(term) || o.User.Email.Contains(term));
        }

        return await PaginateOrdersAsync(q.OrderByDescending(o => o.CreatedAt), query, ct);
    }

    public async Task<OrderDetailDto> GetOrderByIdAsync(Guid orderId, Guid requestingUserId, bool isPrivileged, CancellationToken ct = default)
    {
        var order = await dbContext.Orders.AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .Include(o => o.Payments)
            .Include(o => o.Shipments)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException("Order", orderId);

        if (!isPrivileged && order.UserId != requestingUserId)
            throw new ForbiddenException("You cannot access another customer's order.");

        return MapOrderDetail(order);
    }

    public async Task<OrderDetailDto> CancelOrderAsync(Guid orderId, Guid requestingUserId, bool isPrivileged, CancelOrderRequest request, CancellationToken ct = default)
    {
        var order = await dbContext.Orders
            .Include(o => o.Items)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException("Order", orderId);

        if (!isPrivileged && order.UserId != requestingUserId)
            throw new ForbiddenException("You cannot cancel another customer's order.");

        if (order.Status is OrderStatus.Shipped or OrderStatus.OutForDelivery or OrderStatus.Delivered or OrderStatus.Cancelled)
            throw new BadRequestException($"Order in status '{order.Status}' cannot be cancelled.");

        var previous = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = request.Reason.Trim();
        order.CancelledAt = dateTimeProvider.UtcNow;

        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            FromStatus = previous,
            ToStatus = OrderStatus.Cancelled,
            Notes = request.Reason.Trim(),
            ChangedAt = dateTimeProvider.UtcNow,
            ChangedBy = requestingUserId.ToString()
        });

        // Release reserved inventory
        foreach (var item in order.Items)
        {
            var inv = await dbContext.Inventory.FirstOrDefaultAsync(
                i => i.ProductId == item.ProductId
                     && i.ProductVariantId == item.ProductVariantId
                     && i.WarehouseId == item.WarehouseId, ct);
            if (inv is null) continue;

            var before = inv.QuantityOnHand - inv.QuantityReserved;
            inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Quantity);
            var after = inv.QuantityOnHand - inv.QuantityReserved;

            dbContext.StockTransactions.Add(new StockTransaction
            {
                InventoryId = inv.Id,
                TransactionType = StockTransactionType.Release,
                QuantityChange = item.Quantity,
                QuantityBefore = before,
                QuantityAfter = after,
                ReferenceType = "OrderCancellation",
                ReferenceId = order.OrderNumber,
                Notes = $"Released stock from cancelled order {order.OrderNumber}",
                CreatedBy = requestingUserId.ToString()
            });
        }

        await dbContext.SaveChangesAsync(ct);
        await orderNotifier.NotifyOrderStatusChangedAsync(order.UserId, order.Id, order.OrderNumber, OrderStatus.Cancelled, ct);

        return await GetOrderByIdAsync(orderId, requestingUserId, isPrivileged: true, ct);
    }

    public async Task<OrderDetailDto> UpdateOrderStatusAsync(Guid orderId, UpdateOrderStatusRequest request, CancellationToken ct = default)
    {
        var order = await dbContext.Orders
            .Include(o => o.User)
            .Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == orderId, ct)
            ?? throw new NotFoundException("Order", orderId);

        var prev = order.Status;
        order.Status = request.Status;
        if (request.Status == OrderStatus.Delivered)
            order.DeliveredAt = dateTimeProvider.UtcNow;

        order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            FromStatus = prev,
            ToStatus = request.Status,
            Notes = request.Notes,
            ChangedAt = dateTimeProvider.UtcNow,
            ChangedBy = "operations"
        });

        await dbContext.SaveChangesAsync(ct);
        await orderNotifier.NotifyOrderStatusChangedAsync(order.UserId, order.Id, order.OrderNumber, request.Status, ct);
        return await GetOrderByIdAsync(orderId, order.UserId, isPrivileged: true, ct);
    }

    public async Task<InitiatePaymentResponse> InitiatePaymentAsync(Guid orderId, Guid userId, PaymentProvider provider, CancellationToken ct = default)
    {
        var order = await dbContext.Orders.Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, ct)
            ?? throw new NotFoundException("Order", orderId);

        if (order.Status != OrderStatus.PendingPayment)
            throw new BadRequestException($"Order '{order.OrderNumber}' is not awaiting payment.");

        var gateway = paymentGateways.FirstOrDefault(g => g.Provider == provider)
                      ?? paymentGateways.First(g => g.Provider == PaymentProvider.Mock);

        var gatewayResult = await gateway.CreatePaymentOrderAsync(
            new PaymentOrderRequest(order.Id, order.OrderNumber, order.TotalAmount, order.Currency, order.User.Email, $"{order.User.FirstName} {order.User.LastName}"),
            ct);

        var payment = new Payment
        {
            OrderId = order.Id,
            Provider = gateway.Provider,
            Status = PaymentStatus.Pending,
            IdempotencyKey = $"pay_{order.Id}_{Guid.NewGuid():N}"[..40],
            GatewayOrderId = gatewayResult.GatewayOrderId,
            Amount = order.TotalAmount,
            Currency = order.Currency,
            Transactions =
            [
                new PaymentTransaction
                {
                    TransactionType = PaymentTransactionType.OrderCreation,
                    Status = PaymentStatus.Pending,
                    Amount = order.TotalAmount,
                    Currency = order.Currency,
                    GatewayReference = gatewayResult.GatewayOrderId,
                    RawResponseSummary = $"Initiated via {gateway.Provider}"
                }
            ]
        };

        dbContext.Payments.Add(payment);
        await dbContext.SaveChangesAsync(ct);

        return new InitiatePaymentResponse(
            payment.Id, order.Id, order.OrderNumber, gateway.Provider,
            gatewayResult.GatewayOrderId, gatewayResult.PublicKey, order.TotalAmount, order.Currency);
    }

    public async Task<PaymentDto> VerifyPaymentAsync(Guid userId, VerifyPaymentRequest request, CancellationToken ct = default)
    {
        var payment = await dbContext.Payments
            .Include(p => p.Order).ThenInclude(o => o.Items)
            .Include(p => p.Order).ThenInclude(o => o.StatusHistory)
            .Include(p => p.Order).ThenInclude(o => o.User)
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId && p.Order.UserId == userId, ct)
            ?? throw new NotFoundException("Payment", request.PaymentId);

        if (payment.Status == PaymentStatus.Captured)
            return MapPayment(payment);

        var gateway = paymentGateways.First(g => g.Provider == payment.Provider);
        var isValid = gateway.VerifyPaymentSignature(new PaymentVerificationRequest(
            request.GatewayOrderId, request.GatewayPaymentId, request.Signature));

        if (!isValid)
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = "Payment signature verification failed.";
            dbContext.PaymentTransactions.Add(new PaymentTransaction
            {
                PaymentId = payment.Id,
                TransactionType = PaymentTransactionType.Failure,
                Status = PaymentStatus.Failed,
                Amount = payment.Amount,
                Currency = payment.Currency,
                GatewayReference = request.GatewayPaymentId,
                RawResponseSummary = "Invalid HMAC/signature"
            });
            await dbContext.SaveChangesAsync(ct);
            throw new BadRequestException("Payment signature verification failed.");
        }

        payment.Status = PaymentStatus.Captured;
        payment.GatewayPaymentId = request.GatewayPaymentId;
        payment.SignatureVerified = true;
        payment.PaidAt = dateTimeProvider.UtcNow;

        dbContext.PaymentTransactions.Add(new PaymentTransaction
        {
            PaymentId = payment.Id,
            TransactionType = PaymentTransactionType.Capture,
            Status = PaymentStatus.Captured,
            Amount = payment.Amount,
            Currency = payment.Currency,
            GatewayReference = request.GatewayPaymentId,
            RawResponseSummary = "Verified and captured server-side"
        });

        var prevStatus = payment.Order.Status;
        payment.Order.Status = OrderStatus.Confirmed;
        payment.Order.StatusHistory.Add(new OrderStatusHistory
        {
            OrderId = payment.Order.Id,
            FromStatus = prevStatus,
            ToStatus = OrderStatus.Confirmed,
            Notes = $"Payment captured ({request.GatewayPaymentId})",
            ChangedAt = dateTimeProvider.UtcNow,
            ChangedBy = "payment-gateway"
        });

        // Commit reserved stock into outbound deduction
        foreach (var item in payment.Order.Items)
        {
            var inv = await dbContext.Inventory.FirstOrDefaultAsync(
                i => i.ProductId == item.ProductId && i.ProductVariantId == item.ProductVariantId && i.WarehouseId == item.WarehouseId, ct);
            if (inv is null) continue;

            var before = inv.QuantityOnHand;
            inv.QuantityReserved = Math.Max(0, inv.QuantityReserved - item.Quantity);
            inv.QuantityOnHand = Math.Max(0, inv.QuantityOnHand - item.Quantity);
            dbContext.StockTransactions.Add(new StockTransaction
            {
                InventoryId = inv.Id,
                TransactionType = StockTransactionType.Outbound,
                QuantityChange = -item.Quantity,
                QuantityBefore = before,
                QuantityAfter = inv.QuantityOnHand,
                ReferenceType = "OrderPaid",
                ReferenceId = payment.Order.OrderNumber,
                Notes = "Committed stock after payment capture",
                CreatedBy = "system"
            });
        }

        await dbContext.SaveChangesAsync(ct);
        await orderNotifier.NotifyOrderStatusChangedAsync(payment.Order.UserId, payment.OrderId, payment.Order.OrderNumber, OrderStatus.Confirmed, ct);

        try
        {
            await emailService.SendEmailAsync(
                payment.Order.User.Email,
                $"Order Confirmed – {payment.Order.OrderNumber}",
                $"<p>Your payment of {payment.Currency} {payment.Amount:N2} succeeded. Order <b>{payment.Order.OrderNumber}</b> is confirmed!</p>",
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Order confirmation email failed for {OrderNumber}", payment.Order.OrderNumber);
        }

        return MapPayment(payment);
    }

    public async Task ProcessWebhookAsync(string provider, string eventId, string eventType, string payload, string signature, CancellationToken ct = default)
    {
        var parsedProvider = Enum.TryParse<PaymentProvider>(provider, true, out var p) ? p : PaymentProvider.Razorpay;
        var gateway = paymentGateways.FirstOrDefault(g => g.Provider == parsedProvider)
                      ?? throw new BadRequestException($"Unsupported payment provider '{provider}'.");

        if (!gateway.VerifyWebhookSignature(payload, signature))
            throw new UnauthorizedException("Invalid webhook signature.");

        // Duplicate webhook protection
        if (await dbContext.WebhookEvents.AnyAsync(w => w.Provider == provider && w.EventId == eventId, ct))
        {
            logger.LogInformation("Duplicate webhook ignored: {Provider}/{EventId}", provider, eventId);
            return;
        }

        var payloadHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        var webhookEvent = new WebhookEvent
        {
            Provider = provider,
            EventId = eventId,
            EventType = eventType,
            PayloadHash = payloadHash,
            Processed = true,
            ProcessedAt = dateTimeProvider.UtcNow
        };
        dbContext.WebhookEvents.Add(webhookEvent);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<PaymentDto>> GetPaymentsAsync(PaymentStatus? status, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Payments.AsNoTracking().Include(p => p.Order).AsQueryable();
        if (status.HasValue) q = q.Where(p => p.Status == status.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(p => p.CreatedAt)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize)
            .Select(p => MapPayment(p))
            .ToListAsync(ct);

        return new PagedResult<PaymentDto> { Items = items, PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<ValidateCouponResponse> ValidateCouponAsync(Guid userId, string code, decimal subTotal, CancellationToken ct = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var coupon = await dbContext.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == normalized, ct);
        if (coupon is null)
            return new ValidateCouponResponse(false, normalized, 0, "Coupon code not found.");

        return await EvaluateCouponAsync(userId, coupon, subTotal, dateTimeProvider.UtcNow, ct);
    }

    public async Task<IReadOnlyList<CouponDto>> GetCouponsAsync(CancellationToken ct = default)
        => await dbContext.Coupons.AsNoTracking().OrderByDescending(c => c.CreatedAt)
            .Select(c => new CouponDto(c.Id, c.Code, c.Description, c.DiscountType, c.DiscountValue, c.MinimumOrderAmount, c.MaximumDiscountAmount, c.MaxUsageTotal, c.MaxUsagePerUser, c.UsedCount, c.ValidFrom, c.ValidTo, c.IsActive))
            .ToListAsync(ct);

    public async Task<CouponDto> CreateCouponAsync(UpsertCouponRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Coupons.AnyAsync(c => c.Code == code, ct))
            throw new ConflictException($"Coupon '{code}' already exists.");

        var coupon = new Coupon
        {
            Code = code,
            Description = request.Description.Trim(),
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            MinimumOrderAmount = request.MinimumOrderAmount,
            MaximumDiscountAmount = request.MaximumDiscountAmount,
            MaxUsageTotal = request.MaxUsageTotal,
            MaxUsagePerUser = request.MaxUsagePerUser,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            IsActive = request.IsActive
        };
        dbContext.Coupons.Add(coupon);
        await dbContext.SaveChangesAsync(ct);
        return new CouponDto(coupon.Id, coupon.Code, coupon.Description, coupon.DiscountType, coupon.DiscountValue, coupon.MinimumOrderAmount, coupon.MaximumDiscountAmount, coupon.MaxUsageTotal, coupon.MaxUsagePerUser, coupon.UsedCount, coupon.ValidFrom, coupon.ValidTo, coupon.IsActive);
    }

    public async Task<CouponDto> UpdateCouponAsync(Guid id, UpsertCouponRequest request, CancellationToken ct = default)
    {
        var coupon = await dbContext.Coupons.FindAsync([id], ct) ?? throw new NotFoundException("Coupon", id);
        coupon.Code = request.Code.Trim().ToUpperInvariant();
        coupon.Description = request.Description.Trim();
        coupon.DiscountType = request.DiscountType;
        coupon.DiscountValue = request.DiscountValue;
        coupon.MinimumOrderAmount = request.MinimumOrderAmount;
        coupon.MaximumDiscountAmount = request.MaximumDiscountAmount;
        coupon.MaxUsageTotal = request.MaxUsageTotal;
        coupon.MaxUsagePerUser = request.MaxUsagePerUser;
        coupon.ValidFrom = request.ValidFrom;
        coupon.ValidTo = request.ValidTo;
        coupon.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(ct);
        return new CouponDto(coupon.Id, coupon.Code, coupon.Description, coupon.DiscountType, coupon.DiscountValue, coupon.MinimumOrderAmount, coupon.MaximumDiscountAmount, coupon.MaxUsageTotal, coupon.MaxUsagePerUser, coupon.UsedCount, coupon.ValidFrom, coupon.ValidTo, coupon.IsActive);
    }

    public async Task DeleteCouponAsync(Guid id, CancellationToken ct = default)
    {
        var coupon = await dbContext.Coupons.FindAsync([id], ct) ?? throw new NotFoundException("Coupon", id);
        dbContext.Coupons.Remove(coupon);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<DiscountDto>> GetDiscountsAsync(CancellationToken ct = default)
        => await dbContext.Discounts.AsNoTracking().OrderByDescending(d => d.CreatedAt)
            .Select(d => new DiscountDto(d.Id, d.Name, d.Description, d.DiscountType, d.DiscountValue, d.StartDate, d.EndDate, d.IsActive))
            .ToListAsync(ct);

    public async Task<DiscountDto> CreateDiscountAsync(UpsertDiscountRequest request, CancellationToken ct = default)
    {
        var discount = new Discount
        {
            Name = request.Name.Trim(),
            Description = request.Description,
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            IsActive = request.IsActive
        };
        dbContext.Discounts.Add(discount);
        await dbContext.SaveChangesAsync(ct);
        return new DiscountDto(discount.Id, discount.Name, discount.Description, discount.DiscountType, discount.DiscountValue, discount.StartDate, discount.EndDate, discount.IsActive);
    }

    public async Task<DiscountDto> UpdateDiscountAsync(Guid id, UpsertDiscountRequest request, CancellationToken ct = default)
    {
        var discount = await dbContext.Discounts.FindAsync([id], ct) ?? throw new NotFoundException("Discount", id);
        discount.Name = request.Name.Trim();
        discount.Description = request.Description;
        discount.DiscountType = request.DiscountType;
        discount.DiscountValue = request.DiscountValue;
        discount.StartDate = request.StartDate;
        discount.EndDate = request.EndDate;
        discount.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(ct);
        return new DiscountDto(discount.Id, discount.Name, discount.Description, discount.DiscountType, discount.DiscountValue, discount.StartDate, discount.EndDate, discount.IsActive);
    }

    private async Task<ValidateCouponResponse> EvaluateCouponAsync(Guid userId, Coupon coupon, decimal subTotal, DateTimeOffset now, CancellationToken ct)
    {
        if (!coupon.IsActive || now < coupon.ValidFrom || now > coupon.ValidTo)
            return new ValidateCouponResponse(false, coupon.Code, 0, "This coupon is expired or inactive.");
        if (subTotal < coupon.MinimumOrderAmount)
            return new ValidateCouponResponse(false, coupon.Code, 0, $"Minimum order amount of ₹{coupon.MinimumOrderAmount:N0} is required.");
        if (coupon.MaxUsageTotal.HasValue && coupon.UsedCount >= coupon.MaxUsageTotal.Value)
            return new ValidateCouponResponse(false, coupon.Code, 0, "This coupon has reached its usage limit.");

        var userUses = await dbContext.CouponUsage.CountAsync(cu => cu.CouponId == coupon.Id && cu.UserId == userId, ct);
        if (userUses >= coupon.MaxUsagePerUser)
            return new ValidateCouponResponse(false, coupon.Code, 0, "You have already used this coupon the maximum number of times.");

        var strategy = PricingStrategyFactory.Create(coupon.DiscountType, coupon.DiscountValue);
        var discount = strategy.CalculateDiscount(Money.Inr(subTotal), coupon.MaximumDiscountAmount).Amount;

        return new ValidateCouponResponse(true, coupon.Code, discount, $"Coupon applied ({strategy.StrategyName})! You save ₹{discount:N2}.");
    }

    private static async Task<PagedResult<OrderSummaryDto>> PaginateOrdersAsync(IQueryable<Order> query, PaginationQuery paging, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip((Math.Max(1, paging.PageNumber) - 1) * paging.PageSize).Take(paging.PageSize)
            .Select(o => new OrderSummaryDto(o.Id, o.OrderNumber, o.UserId, $"{o.User.FirstName} {o.User.LastName}", o.User.Email, o.Status, o.SubTotal, o.DiscountAmount, o.TaxAmount, o.ShippingFee, o.TotalAmount, o.Items.Sum(i => i.Quantity), o.CreatedAt))
            .ToListAsync(ct);
        return new PagedResult<OrderSummaryDto> { Items = items, PageNumber = Math.Max(1, paging.PageNumber), PageSize = paging.PageSize, TotalCount = total };
    }

    private static OrderDetailDto MapOrderDetail(Order o) => new(
        o.Id, o.OrderNumber, o.UserId, $"{o.User.FirstName} {o.User.LastName}", o.User.Email,
        o.Status, o.Currency, o.SubTotal, o.DiscountAmount, o.TaxAmount, o.ShippingFee, o.TotalAmount,
        o.CouponCode, o.ShippingAddressJson, o.Notes, o.CancellationReason, o.CreatedAt, o.DeliveredAt,
        o.Items.Select(i => new OrderItemDto(i.Id, i.ProductId, i.ProductVariantId, i.ProductNameSnapshot, i.SkuSnapshot, i.VariantSnapshot, i.ProductImageSnapshot, i.Quantity, i.UnitPrice, i.TaxRatePercent, i.TaxAmount, i.LineTotal)).ToList(),
        o.StatusHistory.OrderBy(h => h.ChangedAt).Select(h => new OrderStatusHistoryDto(h.FromStatus, h.ToStatus, h.Notes, h.ChangedAt, h.ChangedBy)).ToList(),
        o.Payments.OrderByDescending(p => p.CreatedAt).FirstOrDefault()?.Status.ToString(),
        o.Shipments.OrderByDescending(s => s.CreatedAt).FirstOrDefault()?.TrackingNumber);

    private static PaymentDto MapPayment(Payment p) => new(
        p.Id, p.OrderId, p.Order.OrderNumber, p.Provider, p.Status, p.GatewayOrderId, p.GatewayPaymentId,
        p.Amount, p.RefundedAmount, p.Currency, p.SignatureVerified, p.PaidAt, p.CreatedAt);

    private static string SerializeAddress(Domain.Entities.Customers.Address a) => JsonSerializer.Serialize(new
    {
        a.FullName, a.PhoneNumber, a.AddressLine1, a.AddressLine2, a.Landmark, a.City, a.State, a.PostalCode, a.Country
    });
}

