using Microsoft.EntityFrameworkCore;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Operations;
using ShopSphere.Domain.Entities.Identity;
using ShopSphere.Domain.Entities.Inventory;
using ShopSphere.Domain.Entities.Orders;
using ShopSphere.Domain.Entities.Returns;
using ShopSphere.Domain.Entities.Shipping;
using ShopSphere.Domain.Enums;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class OperationsService(
    ShopSphereDbContext dbContext,
    ICurrentUserService currentUserService,
    IPasswordHasherService passwordHasher,
    IOrderNotifier orderNotifier,
    IDateTimeProvider dateTimeProvider,
    IEnumerable<IPaymentGateway> paymentGateways) : IOperationsService
{
    public async Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(CancellationToken ct = default)
        => await dbContext.Warehouses.AsNoTracking()
            .Include(w => w.InventoryItems)
            .OrderBy(w => w.Name)
            .Select(w => new WarehouseDto(
                w.Id, w.Code, w.Name, w.AddressLine1, w.City, w.State, w.PostalCode, w.Country,
                w.ContactEmail, w.ContactPhone, w.IsActive,
                w.InventoryItems.Count,
                w.InventoryItems.Count(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel)))
            .ToListAsync(ct);

    public async Task<WarehouseDto> CreateWarehouseAsync(UpsertWarehouseRequest request, CancellationToken ct = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Warehouses.AnyAsync(w => w.Code == code, ct))
            throw new ConflictException($"Warehouse code '{code}' already exists.");

        var w = new Warehouse
        {
            Code = code, Name = request.Name.Trim(), AddressLine1 = request.AddressLine1.Trim(),
            City = request.City.Trim(), State = request.State.Trim(), PostalCode = request.PostalCode.Trim(),
            Country = request.Country.Trim(), ContactEmail = request.ContactEmail, ContactPhone = request.ContactPhone,
            IsActive = request.IsActive
        };
        dbContext.Warehouses.Add(w);
        await dbContext.SaveChangesAsync(ct);
        return new WarehouseDto(w.Id, w.Code, w.Name, w.AddressLine1, w.City, w.State, w.PostalCode, w.Country, w.ContactEmail, w.ContactPhone, w.IsActive, 0, 0);
    }

    public async Task<WarehouseDto> UpdateWarehouseAsync(Guid id, UpsertWarehouseRequest request, CancellationToken ct = default)
    {
        var w = await dbContext.Warehouses.Include(x => x.InventoryItems).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new NotFoundException("Warehouse", id);

        w.Code = request.Code.Trim().ToUpperInvariant();
        w.Name = request.Name.Trim();
        w.AddressLine1 = request.AddressLine1.Trim();
        w.City = request.City.Trim();
        w.State = request.State.Trim();
        w.PostalCode = request.PostalCode.Trim();
        w.Country = request.Country.Trim();
        w.ContactEmail = request.ContactEmail;
        w.ContactPhone = request.ContactPhone;
        w.IsActive = request.IsActive;
        await dbContext.SaveChangesAsync(ct);

        return new WarehouseDto(w.Id, w.Code, w.Name, w.AddressLine1, w.City, w.State, w.PostalCode, w.Country, w.ContactEmail, w.ContactPhone, w.IsActive, w.InventoryItems.Count, w.InventoryItems.Count(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel));
    }

    public async Task<PagedResult<InventoryItemDto>> GetInventoryAsync(Guid? warehouseId, bool lowStockOnly, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Inventory.AsNoTracking()
            .Include(i => i.Warehouse)
            .Include(i => i.Product)
            .Include(i => i.ProductVariant)
            .AsQueryable();

        if (warehouseId.HasValue) q = q.Where(i => i.WarehouseId == warehouseId.Value);
        if (lowStockOnly) q = q.Where(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(i => i.Product.Name.Contains(term) || i.Product.Sku.Contains(term) || (i.ProductVariant != null && i.ProductVariant.Sku.Contains(term)));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(i => i.QuantityOnHand - i.QuantityReserved)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize)
            .Select(i => new InventoryItemDto(
                i.Id, i.WarehouseId, i.Warehouse.Name, i.ProductId, i.Product.Name,
                i.ProductVariant != null ? i.ProductVariant.Sku : i.Product.Sku,
                i.ProductVariantId, i.ProductVariant != null ? i.ProductVariant.Name : null,
                i.QuantityOnHand, i.QuantityReserved, i.QuantityOnHand - i.QuantityReserved,
                i.ReorderLevel, (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel, i.BinLocation, i.UpdatedAt))
            .ToListAsync(ct);

        return new PagedResult<InventoryItemDto> { Items = items, PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<IReadOnlyList<LowStockAlertDto>> GetLowStockAlertsAsync(CancellationToken ct = default)
    {
        var items = await dbContext.Inventory.AsNoTracking()
            .Include(i => i.Warehouse)
            .Include(i => i.Product)
            .Include(i => i.ProductVariant)
            .Where(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel)
            .OrderBy(i => i.QuantityOnHand - i.QuantityReserved)
            .Take(50)
            .ToListAsync(ct);

        return items.Select(i =>
        {
            var available = Math.Max(0, i.QuantityOnHand - i.QuantityReserved);
            var severity = available == 0 ? "Critical" : available <= 5 ? "High" : "Warning";
            var suggested = Math.Max(20, (i.ReorderLevel * 3) - available);
            return new LowStockAlertDto(
                i.Id, i.WarehouseId, i.Warehouse.Name, i.ProductId, i.Product.Name,
                i.ProductVariant?.Sku ?? i.Product.Sku,
                available, i.ReorderLevel, severity, suggested);
        }).ToList();
    }

    public async Task<InventoryItemDto> AdjustInventoryAsync(AdjustInventoryRequest request, CancellationToken ct = default)
    {
        var inv = await dbContext.Inventory
            .Include(i => i.Warehouse).Include(i => i.Product).Include(i => i.ProductVariant)
            .FirstOrDefaultAsync(i => i.Id == request.InventoryId, ct)
            ?? throw new NotFoundException("InventoryItem", request.InventoryId);

        var before = inv.QuantityOnHand;
        var after = before + request.QuantityChange;
        if (after < inv.QuantityReserved)
            throw new BadRequestException($"Cannot reduce stock below currently reserved quantity ({inv.QuantityReserved}).");

        inv.QuantityOnHand = after;
        dbContext.StockTransactions.Add(new StockTransaction
        {
            InventoryId = inv.Id,
            TransactionType = request.TransactionType,
            QuantityChange = request.QuantityChange,
            QuantityBefore = before,
            QuantityAfter = after,
            ReferenceType = "ManualAdjustment",
            Notes = request.Notes,
            CreatedBy = currentUserService.Email ?? "operations"
        });

        await dbContext.SaveChangesAsync(ct);

        var available = inv.QuantityOnHand - inv.QuantityReserved;
        if (available <= inv.ReorderLevel)
        {
            await orderNotifier.NotifyLowStockAsync(inv.WarehouseId, inv.ProductId, inv.ProductVariant?.Sku ?? inv.Product.Sku, available, inv.ReorderLevel, ct);
        }

        return new InventoryItemDto(inv.Id, inv.WarehouseId, inv.Warehouse.Name, inv.ProductId, inv.Product.Name,
            inv.ProductVariant?.Sku ?? inv.Product.Sku, inv.ProductVariantId, inv.ProductVariant?.Name,
            inv.QuantityOnHand, inv.QuantityReserved, available, inv.ReorderLevel, available <= inv.ReorderLevel, inv.BinLocation, inv.UpdatedAt);
    }

    public async Task<InventoryItemDto> AllocateInventoryAsync(AllocateInventoryRequest request, CancellationToken ct = default)
    {
        var existing = await dbContext.Inventory.FirstOrDefaultAsync(
            i => i.WarehouseId == request.WarehouseId && i.ProductId == request.ProductId && i.ProductVariantId == request.ProductVariantId, ct);

        if (existing is not null)
        {
            return await AdjustInventoryAsync(new AdjustInventoryRequest(existing.Id, StockTransactionType.Inbound, request.Quantity, "Stock allocation"), ct);
        }

        var inv = new InventoryItem
        {
            WarehouseId = request.WarehouseId,
            ProductId = request.ProductId,
            ProductVariantId = request.ProductVariantId,
            QuantityOnHand = Math.Max(0, request.Quantity),
            ReorderLevel = request.ReorderLevel,
            BinLocation = request.BinLocation
        };
        dbContext.Inventory.Add(inv);
        await dbContext.SaveChangesAsync(ct);

        dbContext.StockTransactions.Add(new StockTransaction
        {
            InventoryId = inv.Id,
            TransactionType = StockTransactionType.Inbound,
            QuantityChange = inv.QuantityOnHand,
            QuantityBefore = 0,
            QuantityAfter = inv.QuantityOnHand,
            ReferenceType = "Allocation",
            Notes = "Initial allocation",
            CreatedBy = currentUserService.Email ?? "operations"
        });
        await dbContext.SaveChangesAsync(ct);

        return (await GetInventoryAsync(request.WarehouseId, false, new PaginationQuery { PageSize = 100 }, ct)).Items.First(x => x.Id == inv.Id);
    }

    public async Task<PagedResult<StockTransactionDto>> GetStockTransactionsAsync(Guid? inventoryId, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.StockTransactions.AsNoTracking()
            .Include(t => t.Inventory).ThenInclude(i => i.Warehouse)
            .Include(t => t.Inventory).ThenInclude(i => i.Product)
            .Include(t => t.Inventory).ThenInclude(i => i.ProductVariant)
            .AsQueryable();

        if (inventoryId.HasValue) q = q.Where(t => t.InventoryId == inventoryId.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(t => t.CreatedAt)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize)
            .Select(t => new StockTransactionDto(
                t.Id, t.InventoryId, t.Inventory.Warehouse.Name, t.Inventory.Product.Name,
                t.Inventory.ProductVariant != null ? t.Inventory.ProductVariant.Sku : t.Inventory.Product.Sku,
                t.TransactionType, t.QuantityChange, t.QuantityBefore, t.QuantityAfter,
                t.ReferenceType, t.ReferenceId, t.Notes, t.CreatedAt, t.CreatedBy))
            .ToListAsync(ct);

        return new PagedResult<StockTransactionDto> { Items = items, PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<PagedResult<ShipmentDto>> GetShipmentsAsync(ShipmentStatus? status, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Shipments.AsNoTracking()
            .Include(s => s.Order).Include(s => s.Warehouse).Include(s => s.TrackingEvents).AsQueryable();
        if (status.HasValue) q = q.Where(s => s.Status == status.Value);

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(s => s.CreatedAt)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        return new PagedResult<ShipmentDto> { Items = rows.Select(MapShipment).ToList(), PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<ShipmentDto> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken ct = default)
    {
        var order = await dbContext.Orders.Include(o => o.StatusHistory).FirstOrDefaultAsync(o => o.Id == request.OrderId, ct)
            ?? throw new NotFoundException("Order", request.OrderId);
        var warehouse = await dbContext.Warehouses.FindAsync([request.WarehouseId], ct)
            ?? throw new NotFoundException("Warehouse", request.WarehouseId);

        var now = dateTimeProvider.UtcNow;
        var shipment = new Shipment
        {
            OrderId = order.Id,
            WarehouseId = warehouse.Id,
            TrackingNumber = $"TRK-{order.OrderNumber}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}",
            CarrierName = request.CarrierName.Trim(),
            Status = ShipmentStatus.LabelCreated,
            ShippingCost = request.ShippingCost,
            EstimatedDeliveryDate = request.EstimatedDeliveryDate ?? now.AddDays(4),
            Notes = request.Notes,
            TrackingEvents =
            [
                new ShipmentTracking { Status = ShipmentStatus.LabelCreated, Location = warehouse.City, Description = "Shipment label generated", EventTime = now }
            ]
        };

        var prev = order.Status;
        order.Status = OrderStatus.Packed;
        order.StatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, FromStatus = prev, ToStatus = OrderStatus.Packed, Notes = $"Shipment created ({shipment.TrackingNumber})", ChangedAt = now, ChangedBy = currentUserService.Email ?? "operations" });

        dbContext.Shipments.Add(shipment);
        await dbContext.SaveChangesAsync(ct);
        await orderNotifier.NotifyOrderStatusChangedAsync(order.UserId, order.Id, order.OrderNumber, OrderStatus.Packed, ct);

        shipment.Order = order;
        shipment.Warehouse = warehouse;
        return MapShipment(shipment);
    }

    public async Task<ShipmentDto> UpdateShipmentStatusAsync(Guid shipmentId, UpdateShipmentStatusRequest request, CancellationToken ct = default)
    {
        var shipment = await dbContext.Shipments
            .Include(s => s.Order).ThenInclude(o => o.StatusHistory)
            .Include(s => s.Warehouse).Include(s => s.TrackingEvents)
            .FirstOrDefaultAsync(s => s.Id == shipmentId, ct)
            ?? throw new NotFoundException("Shipment", shipmentId);

        var now = dateTimeProvider.UtcNow;
        shipment.Status = request.Status;
        if (request.Status == ShipmentStatus.PickedUp || request.Status == ShipmentStatus.InTransit)
            shipment.ShippedAt ??= now;
        if (request.Status == ShipmentStatus.Delivered)
            shipment.DeliveredAt = now;

        dbContext.ShipmentTracking.Add(new ShipmentTracking
        {
            ShipmentId = shipment.Id, Status = request.Status, Location = request.Location.Trim(), Description = request.Description.Trim(), EventTime = now
        });

        var mappedOrderStatus = request.Status switch
        {
            ShipmentStatus.PickedUp or ShipmentStatus.InTransit => OrderStatus.Shipped,
            ShipmentStatus.OutForDelivery => OrderStatus.OutForDelivery,
            ShipmentStatus.Delivered => OrderStatus.Delivered,
            _ => (OrderStatus?)null
        };

        if (mappedOrderStatus.HasValue && shipment.Order.Status != mappedOrderStatus.Value)
        {
            var prev = shipment.Order.Status;
            shipment.Order.Status = mappedOrderStatus.Value;
            if (mappedOrderStatus.Value == OrderStatus.Delivered)
                shipment.Order.DeliveredAt = now;
            dbContext.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = shipment.OrderId, FromStatus = prev, ToStatus = mappedOrderStatus.Value, Notes = request.Description, ChangedAt = now, ChangedBy = currentUserService.Email ?? "delivery" });
            await orderNotifier.NotifyOrderStatusChangedAsync(shipment.Order.UserId, shipment.OrderId, shipment.Order.OrderNumber, mappedOrderStatus.Value, ct);
        }

        await dbContext.SaveChangesAsync(ct);
        return MapShipment(shipment);
    }

    public async Task<ShipmentDto?> TrackByOrderIdAsync(Guid orderId, CancellationToken ct = default)
    {
        var shipment = await dbContext.Shipments.AsNoTracking()
            .Include(s => s.Order).Include(s => s.Warehouse).Include(s => s.TrackingEvents)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(s => s.OrderId == orderId, ct);

        return shipment is null ? null : MapShipment(shipment);
    }

    public async Task<ReturnDto> CreateReturnAsync(Guid userId, CreateReturnRequest request, CancellationToken ct = default)
    {
        var order = await dbContext.Orders.Include(o => o.Items).Include(o => o.StatusHistory)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId && o.UserId == userId, ct)
            ?? throw new NotFoundException("Order", request.OrderId);

        if (order.Status != OrderStatus.Delivered)
            throw new BadRequestException("Returns can only be requested for delivered orders.");

        var returnEntity = new ReturnRequest
        {
            ReturnNumber = $"RET-{DateTimeOffset.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}",
            OrderId = order.Id,
            UserId = userId,
            Status = ReturnStatus.Requested,
            Reason = request.Reason.Trim(),
            CustomerNotes = request.CustomerNotes
        };

        decimal requestedTotal = 0;
        foreach (var input in request.Items)
        {
            var orderItem = order.Items.FirstOrDefault(i => i.Id == input.OrderItemId)
                ?? throw new NotFoundException("OrderItem", input.OrderItemId);
            if (input.Quantity <= 0 || input.Quantity > orderItem.Quantity)
                throw new BadRequestException($"Invalid return quantity for '{orderItem.ProductNameSnapshot}'.");

            var refundAmount = Math.Round((orderItem.LineTotal / orderItem.Quantity) * input.Quantity, 2);
            requestedTotal += refundAmount;
            returnEntity.Items.Add(new ReturnItem
            {
                OrderItemId = orderItem.Id,
                Quantity = input.Quantity,
                Condition = input.Condition,
                RefundAmount = refundAmount
            });
        }

        returnEntity.RequestedRefundAmount = requestedTotal;
        order.Status = OrderStatus.ReturnRequested;
        dbContext.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, FromStatus = OrderStatus.Delivered, ToStatus = OrderStatus.ReturnRequested, Notes = $"Return requested: {returnEntity.ReturnNumber}", ChangedAt = dateTimeProvider.UtcNow, ChangedBy = userId.ToString() });

        dbContext.Returns.Add(returnEntity);
        await dbContext.SaveChangesAsync(ct);

        var loaded = await dbContext.Returns.AsNoTracking()
            .Include(r => r.Order).Include(r => r.User).Include(r => r.Items).ThenInclude(i => i.OrderItem)
            .FirstAsync(r => r.Id == returnEntity.Id, ct);
        return MapReturn(loaded);
    }

    public async Task<PagedResult<ReturnDto>> GetMyReturnsAsync(Guid userId, PaginationQuery query, CancellationToken ct = default)
        => await QueryReturnsAsync(userId, null, query, ct);

    public async Task<PagedResult<ReturnDto>> GetAllReturnsAsync(ReturnStatus? status, PaginationQuery query, CancellationToken ct = default)
        => await QueryReturnsAsync(null, status, query, ct);

    public async Task<ReturnDto> ProcessReturnAsync(Guid returnId, ProcessReturnRequest request, CancellationToken ct = default)
    {
        var ret = await dbContext.Returns
            .Include(r => r.Order).ThenInclude(o => o.Payments)
            .Include(r => r.User)
            .Include(r => r.Items).ThenInclude(i => i.OrderItem)
            .FirstOrDefaultAsync(r => r.Id == returnId, ct)
            ?? throw new NotFoundException("ReturnRequest", returnId);

        ret.Status = request.Status;
        ret.AdminNotes = request.AdminNotes;
        ret.ProcessedAt = dateTimeProvider.UtcNow;

        if (request.RestockItems)
        {
            foreach (var ri in ret.Items.Where(x => !x.RestockApproved))
            {
                ri.RestockApproved = true;
                var inv = await dbContext.Inventory.FirstOrDefaultAsync(
                    i => i.ProductId == ri.OrderItem.ProductId && i.ProductVariantId == ri.OrderItem.ProductVariantId && i.WarehouseId == ri.OrderItem.WarehouseId, ct);
                if (inv is null) continue;
                var before = inv.QuantityOnHand;
                inv.QuantityOnHand += ri.Quantity;
                dbContext.StockTransactions.Add(new StockTransaction
                {
                    InventoryId = inv.Id, TransactionType = StockTransactionType.ReturnRestock,
                    QuantityChange = ri.Quantity, QuantityBefore = before, QuantityAfter = inv.QuantityOnHand,
                    ReferenceType = "Return", ReferenceId = ret.ReturnNumber, Notes = "Restocked approved return",
                    CreatedBy = currentUserService.Email ?? "operations"
                });
            }
        }

        if (request.Status == ReturnStatus.Refunded)
        {
            var refundAmount = request.ApprovedRefundAmount ?? ret.RequestedRefundAmount;
            ret.ApprovedRefundAmount = refundAmount;
            var payment = ret.Order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.Captured);
            if (payment is not null && !string.IsNullOrWhiteSpace(payment.GatewayPaymentId))
            {
                var gateway = paymentGateways.First(g => g.Provider == payment.Provider);
                var result = await gateway.RefundPaymentAsync(payment.GatewayPaymentId, refundAmount, payment.Currency, ct);
                if (result.Success)
                {
                    ret.RefundReference = result.RefundReference;
                    payment.RefundedAmount += refundAmount;
                    payment.Status = payment.RefundedAmount >= payment.Amount ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
                    ret.Order.Status = OrderStatus.Refunded;
                }
            }
        }

        await dbContext.SaveChangesAsync(ct);
        return MapReturn(ret);
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken ct = default)
    {
        var now = dateTimeProvider.UtcNow;
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var validOrders = await dbContext.Orders.AsNoTracking()
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.PendingPayment)
            .Include(o => o.Items)
            .ToListAsync(ct);

        var totalRevenue = validOrders.Sum(o => o.TotalAmount);
        var monthRevenue = validOrders.Where(o => o.CreatedAt >= monthStart).Sum(o => o.TotalAmount);
        var totalOrders = await dbContext.Orders.CountAsync(ct);
        var pendingOrders = await dbContext.Orders.CountAsync(o => o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Processing || o.Status == OrderStatus.PendingPayment, ct);
        var totalCustomers = await dbContext.Users.CountAsync(u => u.UserRoles.Any(ur => ur.Role.Name == "Customer"), ct);
        var totalProducts = await dbContext.Products.CountAsync(ct);
        var lowStock = await dbContext.Inventory.CountAsync(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel, ct);
        var pendingReturns = await dbContext.Returns.CountAsync(r => r.Status == ReturnStatus.Requested, ct);

        var revenueSeries = Enumerable.Range(0, 6)
            .Select(offset => monthStart.AddMonths(-(5 - offset)))
            .Select(m => new RevenuePointDto(
                m.ToString("MMM yyyy"),
                validOrders.Where(o => o.CreatedAt.Year == m.Year && o.CreatedAt.Month == m.Month).Sum(o => o.TotalAmount),
                validOrders.Count(o => o.CreatedAt.Year == m.Year && o.CreatedAt.Month == m.Month)))
            .ToList();

        var topProducts = validOrders.SelectMany(o => o.Items)
            .GroupBy(i => new { i.ProductId, i.ProductNameSnapshot })
            .Select(g => new TopProductDto(g.Key.ProductId, g.Key.ProductNameSnapshot, g.Sum(x => x.Quantity), g.Sum(x => x.LineTotal)))
            .OrderByDescending(x => x.Revenue).Take(5).ToList();

        return new AdminDashboardDto(totalRevenue, monthRevenue, totalOrders, pendingOrders, totalCustomers, totalProducts, lowStock, pendingReturns, revenueSeries, topProducts);
    }

    public async Task<OpsDashboardDto> GetOpsDashboardAsync(CancellationToken ct = default)
        => new(
            await dbContext.Warehouses.CountAsync(w => w.IsActive, ct),
            await dbContext.Inventory.CountAsync(ct),
            await dbContext.Inventory.CountAsync(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel, ct),
            await dbContext.Orders.CountAsync(o => o.Status == OrderStatus.Confirmed || o.Status == OrderStatus.Processing, ct),
            await dbContext.Shipments.CountAsync(s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.ReturnedToOrigin, ct),
            await dbContext.Returns.CountAsync(r => r.Status == ReturnStatus.Requested || r.Status == ReturnStatus.Approved, ct));

    public async Task<PagedResult<AdminUserDto>> GetUsersAsync(string? role, PaginationQuery query, CancellationToken ct = default)
    {
        var q = dbContext.Users.AsNoTracking().Include(u => u.UserRoles).ThenInclude(ur => ur.Role).AsQueryable();
        if (!string.IsNullOrWhiteSpace(role)) q = q.Where(u => u.UserRoles.Any(ur => ur.Role.Name == role));
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(u => u.Email.Contains(term) || u.FirstName.Contains(term) || u.LastName.Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.CreatedAt)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize)
            .Select(u => new AdminUserDto(u.Id, u.Email, u.FirstName, u.LastName, u.PhoneNumber, u.IsActive, u.UserRoles.Select(ur => ur.Role.Name).ToList(), u.CreatedAt, u.LastLoginAt))
            .ToListAsync(ct);

        return new PagedResult<AdminUserDto> { Items = items, PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<AdminUserDto> CreateUserAsync(CreateAdminUserRequest request, CancellationToken ct = default)
    {
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await dbContext.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail, ct))
            throw new ConflictException($"An account with email '{request.Email}' already exists.");

        if (!currentUserService.IsInRole("SuperAdmin") && request.Roles.Contains("SuperAdmin"))
            throw new ForbiddenException("Only a SuperAdmin can assign the SuperAdmin role.");

        var targetRoles = await dbContext.Roles.Where(r => request.Roles.Contains(r.Name)).ToListAsync(ct);
        if (targetRoles.Count == 0)
            throw new BadRequestException("At least one valid role must be assigned.");

        var user = new User
        {
            Email = request.Email.Trim().ToLowerInvariant(),
            NormalizedEmail = normalizedEmail,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            IsActive = request.IsActive
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        dbContext.Users.Add(user);

        foreach (var r in targetRoles)
        {
            dbContext.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = r.Id });
        }

        await dbContext.SaveChangesAsync(ct);
        return new AdminUserDto(user.Id, user.Email, user.FirstName, user.LastName, user.PhoneNumber, user.IsActive, targetRoles.Select(r => r.Name).ToList(), user.CreatedAt, user.LastLoginAt);
    }

    public async Task<AdminUserDto> UpdateUserRolesAsync(Guid userId, UpdateUserRolesRequest request, CancellationToken ct = default)
    {
        var user = await dbContext.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User", userId);

        var callerIsSuperAdmin = currentUserService.IsInRole("SuperAdmin");
        if (!callerIsSuperAdmin)
        {
            if (user.UserRoles.Any(ur => ur.Role.Name == "SuperAdmin") || request.Roles.Contains("SuperAdmin"))
                throw new ForbiddenException("Only a SuperAdmin can assign or modify the SuperAdmin role.");
        }

        var targetRoles = await dbContext.Roles.Where(r => request.Roles.Contains(r.Name)).ToListAsync(ct);
        if (targetRoles.Count == 0)
            throw new BadRequestException("At least one valid role must be assigned.");

        if (!string.IsNullOrWhiteSpace(request.FirstName)) user.FirstName = request.FirstName.Trim();
        if (!string.IsNullOrWhiteSpace(request.LastName)) user.LastName = request.LastName.Trim();
        if (request.PhoneNumber is not null) user.PhoneNumber = request.PhoneNumber.Trim();
        user.IsActive = request.IsActive;

        dbContext.UserRoles.RemoveRange(user.UserRoles);
        foreach (var r in targetRoles)
        {
            dbContext.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = r.Id });
        }

        await dbContext.SaveChangesAsync(ct);
        return new AdminUserDto(user.Id, user.Email, user.FirstName, user.LastName, user.PhoneNumber, user.IsActive, targetRoles.Select(r => r.Name).ToList(), user.CreatedAt, user.LastLoginAt);
    }

    public async Task DeleteUserAsync(Guid userId, CancellationToken ct = default)
    {
        if (currentUserService.UserId == userId)
            throw new BadRequestException("You cannot delete your own account.");

        var user = await dbContext.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("User", userId);

        if (!currentUserService.IsInRole("SuperAdmin") && user.UserRoles.Any(ur => ur.Role.Name == "SuperAdmin"))
            throw new ForbiddenException("Only a SuperAdmin can delete a SuperAdmin account.");

        // Revoke active refresh tokens and disable account before soft-deleting
        var now = dateTimeProvider.UtcNow;
        foreach (var token in user.RefreshTokens.Where(rt => rt.RevokedAt == null))
        {
            token.RevokedAt = now;
            token.ReasonRevoked = "Account deleted by admin";
        }

        user.IsActive = false;
        dbContext.Users.Remove(user); // AuditableEntityInterceptor converts this into a soft delete
        await dbContext.SaveChangesAsync(ct);
    }

    private async Task<PagedResult<ReturnDto>> QueryReturnsAsync(Guid? userId, ReturnStatus? status, PaginationQuery query, CancellationToken ct)
    {
        var q = dbContext.Returns.AsNoTracking()
            .Include(r => r.Order).Include(r => r.User).Include(r => r.Items).ThenInclude(i => i.OrderItem).AsQueryable();
        if (userId.HasValue) q = q.Where(r => r.UserId == userId.Value);
        if (status.HasValue) q = q.Where(r => r.Status == status.Value);

        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(r => r.CreatedAt)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);

        return new PagedResult<ReturnDto> { Items = rows.Select(MapReturn).ToList(), PageNumber = Math.Max(1, query.PageNumber), PageSize = query.PageSize, TotalCount = total };
    }

    private static ShipmentDto MapShipment(Shipment s) => new(
        s.Id, s.OrderId, s.Order.OrderNumber, s.WarehouseId, s.Warehouse.Name, s.TrackingNumber,
        s.CarrierName, s.Status, s.EstimatedDeliveryDate, s.ShippedAt, s.DeliveredAt,
        s.TrackingEvents.OrderByDescending(t => t.EventTime).Select(t => new ShipmentTrackingDto(t.Status, t.Location, t.Description, t.EventTime)).ToList());

    private static ReturnDto MapReturn(ReturnRequest r) => new(
        r.Id, r.ReturnNumber, r.OrderId, r.Order.OrderNumber, r.UserId, $"{r.User.FirstName} {r.User.LastName}",
        r.Status, r.Reason, r.RequestedRefundAmount, r.ApprovedRefundAmount, r.RefundReference, r.CreatedAt,
        r.Items.Select(i => new ReturnItemDto(i.Id, i.OrderItemId, i.OrderItem.ProductNameSnapshot, i.Quantity, i.Condition, i.RefundAmount, i.RestockApproved)).ToList());
}

