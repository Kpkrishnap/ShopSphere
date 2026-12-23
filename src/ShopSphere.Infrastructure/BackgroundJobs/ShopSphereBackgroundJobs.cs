using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopSphere.Application.Common.Interfaces;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.BackgroundJobs;

public sealed class ShopSphereBackgroundJobs(
    ShopSphereDbContext dbContext,
    IOrderNotifier orderNotifier,
    IDateTimeProvider dateTimeProvider,
    ILogger<ShopSphereBackgroundJobs> logger)
{
    public async Task ScanLowStockAsync(CancellationToken cancellationToken = default)
    {
        var lowStockItems = await dbContext.Inventory
            .AsNoTracking()
            .Include(i => i.Product)
            .Include(i => i.ProductVariant)
            .Where(i => (i.QuantityOnHand - i.QuantityReserved) <= i.ReorderLevel)
            .ToListAsync(cancellationToken);

        foreach (var item in lowStockItems)
        {
            var sku = item.ProductVariant?.Sku ?? item.Product.Sku;
            var available = Math.Max(0, item.QuantityOnHand - item.QuantityReserved);
            logger.LogWarning("Low stock alert: SKU {Sku} has {Available} available (reorder level {Reorder}).", sku, available, item.ReorderLevel);
            await orderNotifier.NotifyLowStockAsync(item.WarehouseId, item.ProductId, sku, available, item.ReorderLevel, cancellationToken);
        }
    }

    public async Task CleanupExpiredRefreshTokensAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = dateTimeProvider.UtcNow.AddDays(-7);
        var staleTokens = await dbContext.RefreshTokens
            .Where(rt => rt.ExpiresAt < cutoff || (rt.RevokedAt != null && rt.RevokedAt < cutoff))
            .ToListAsync(cancellationToken);

        if (staleTokens.Count == 0) return;

        dbContext.RefreshTokens.RemoveRange(staleTokens);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Cleaned up {Count} expired/revoked refresh tokens.", staleTokens.Count);
    }
}

