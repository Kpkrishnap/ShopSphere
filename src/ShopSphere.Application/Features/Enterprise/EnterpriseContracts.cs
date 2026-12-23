using ShopSphere.Application.Common.Models;

namespace ShopSphere.Application.Features.Enterprise;

public sealed record AuditLogDto(
    Guid Id,
    Guid? UserId,
    string? UserEmail,
    string Action,
    string EntityName,
    string? EntityId,
    string? IpAddress,
    string? MetadataJson,
    DateTimeOffset Timestamp);

public sealed record SalesReportItemDto(
    string OrderNumber,
    DateTimeOffset OrderDate,
    string CustomerName,
    string CustomerEmail,
    string Status,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal ShippingFee,
    decimal TotalAmount);

public sealed record SalesReportDto(
    DateTimeOffset From,
    DateTimeOffset To,
    int OrderCount,
    decimal GrossRevenue,
    decimal TotalDiscounts,
    decimal TotalTax,
    decimal AverageOrderValue,
    IReadOnlyList<SalesReportItemDto> Rows);

public interface IEnterpriseReportingService
{
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(string? entityName, PaginationQuery query, CancellationToken ct = default);
    Task<SalesReportDto> GetSalesReportAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
    Task<byte[]> ExportOrdersCsvAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct = default);
    Task<byte[]> ExportProductsCsvAsync(CancellationToken ct = default);
}

