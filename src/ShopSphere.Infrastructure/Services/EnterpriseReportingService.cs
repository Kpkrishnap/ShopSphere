using System.Text;
using Microsoft.EntityFrameworkCore;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Enterprise;
using ShopSphere.Domain.Enums;
using ShopSphere.Infrastructure.Persistence;

namespace ShopSphere.Infrastructure.Services;

public sealed class EnterpriseReportingService(ShopSphereDbContext dbContext) : IEnterpriseReportingService
{
    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        string? entityName,
        PaginationQuery query,
        CancellationToken ct = default)
    {
        var q = dbContext.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(entityName))
            q = q.Where(a => a.EntityName == entityName);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(a => a.Action.Contains(term) || (a.UserEmail != null && a.UserEmail.Contains(term)) || a.EntityName.Contains(term));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(a => a.Timestamp)
            .Skip((Math.Max(1, query.PageNumber) - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(a => new AuditLogDto(a.Id, a.UserId, a.UserEmail, a.Action, a.EntityName, a.EntityId, a.IpAddress, a.MetadataJson, a.Timestamp))
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>
        {
            Items = items,
            PageNumber = Math.Max(1, query.PageNumber),
            PageSize = query.PageSize,
            TotalCount = total
        };
    }

    public async Task<SalesReportDto> GetSalesReportAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var orders = await dbContext.Orders.AsNoTracking()
            .Include(o => o.User)
            .Where(o => o.CreatedAt >= from && o.CreatedAt <= to && o.Status != OrderStatus.Cancelled)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(ct);

        var rows = orders.Select(o => new SalesReportItemDto(
            o.OrderNumber,
            o.CreatedAt,
            $"{o.User.FirstName} {o.User.LastName}",
            o.User.Email,
            o.Status.ToString(),
            o.SubTotal,
            o.DiscountAmount,
            o.TaxAmount,
            o.ShippingFee,
            o.TotalAmount)).ToList();

        var gross = rows.Sum(r => r.TotalAmount);
        var count = rows.Count;
        var aov = count == 0 ? 0m : Math.Round(gross / count, 2);

        return new SalesReportDto(
            from,
            to,
            count,
            gross,
            rows.Sum(r => r.DiscountAmount),
            rows.Sum(r => r.TaxAmount),
            aov,
            rows);
    }

    public async Task<byte[]> ExportOrdersCsvAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct = default)
    {
        var q = dbContext.Orders.AsNoTracking().Include(o => o.User).AsQueryable();
        if (from.HasValue) q = q.Where(o => o.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(o => o.CreatedAt <= to.Value);

        var orders = await q.OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
        var sb = new StringBuilder();
        sb.AppendLine("OrderNumber,DateUtc,Customer,Email,Status,SubTotal,Discount,Tax,Shipping,Total,Coupon");
        foreach (var o in orders)
        {
            sb.AppendLine(string.Join(",",
                CsvEscape(o.OrderNumber),
                CsvEscape(o.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")),
                CsvEscape($"{o.User.FirstName} {o.User.LastName}"),
                CsvEscape(o.User.Email),
                CsvEscape(o.Status.ToString()),
                o.SubTotal.ToString("F2"),
                o.DiscountAmount.ToString("F2"),
                o.TaxAmount.ToString("F2"),
                o.ShippingFee.ToString("F2"),
                o.TotalAmount.ToString("F2"),
                CsvEscape(o.CouponCode ?? string.Empty)));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<byte[]> ExportProductsCsvAsync(CancellationToken ct = default)
    {
        var products = await dbContext.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Brand)
            .Include(p => p.InventoryItems)
            .OrderBy(p => p.Sku)
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("SKU,Name,Category,Brand,BasePrice,TaxRatePercent,AvailableStock,Rating,Reviews,IsActive");
        foreach (var p in products)
        {
            var available = p.InventoryItems.Sum(i => Math.Max(0, i.QuantityOnHand - i.QuantityReserved));
            sb.AppendLine(string.Join(",",
                CsvEscape(p.Sku),
                CsvEscape(p.Name),
                CsvEscape(p.Category.Name),
                CsvEscape(p.Brand.Name),
                p.BasePrice.ToString("F2"),
                p.TaxRatePercent.ToString("F2"),
                available,
                p.AverageRating.ToString("F1"),
                p.ReviewCount,
                p.IsActive));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    // RFC-4180 CSV escaping with basic formula-injection neutralization
    private static string CsvEscape(string value)
    {
        var sanitized = value;
        if (sanitized.Length > 0 && sanitized[0] is '=' or '+' or '-' or '@')
            sanitized = "'" + sanitized;

        return $"\"{sanitized.Replace("\"", "\"\"")}\"";
    }
}

