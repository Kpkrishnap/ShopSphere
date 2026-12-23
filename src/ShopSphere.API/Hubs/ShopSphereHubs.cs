using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Domain.Enums;

namespace ShopSphere.API.Hubs;

[Authorize]
public sealed class OrderTrackingHub : Hub
{
    public async Task SubscribeToOrder(string orderId)
        => await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");

    public async Task UnsubscribeFromOrder(string orderId)
        => await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"order-{orderId}");

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{userId}");
        await base.OnConnectedAsync();
    }
}

[Authorize(Roles = "SuperAdmin,Admin,InventoryManager")]
public sealed class InventoryAlertHub : Hub;

public sealed class SignalROrderNotifier(
    IHubContext<OrderTrackingHub> orderHub,
    IHubContext<InventoryAlertHub> inventoryHub) : IOrderNotifier
{
    public async Task NotifyOrderStatusChangedAsync(
        Guid userId,
        Guid orderId,
        string orderNumber,
        OrderStatus status,
        CancellationToken cancellationToken = default)
    {
        var payload = new { orderId, orderNumber, status = status.ToString(), updatedAt = DateTimeOffset.UtcNow };
        await orderHub.Clients.Group($"user-{userId}").SendAsync("OrderStatusUpdated", payload, cancellationToken);
        await orderHub.Clients.Group($"order-{orderId}").SendAsync("OrderStatusUpdated", payload, cancellationToken);
    }

    public async Task NotifyLowStockAsync(
        Guid warehouseId,
        Guid productId,
        string sku,
        int quantityAvailable,
        int reorderLevel,
        CancellationToken cancellationToken = default)
    {
        var payload = new { warehouseId, productId, sku, quantityAvailable, reorderLevel, detectedAt = DateTimeOffset.UtcNow };
        await inventoryHub.Clients.All.SendAsync("LowStockAlert", payload, cancellationToken);
    }
}

