using ShopSphere.Application.Common.Models;
using ShopSphere.Domain.Enums;

namespace ShopSphere.Application.Features.Operations;

public sealed record WarehouseDto(
    Guid Id,
    string Code,
    string Name,
    string AddressLine1,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? ContactEmail,
    string? ContactPhone,
    bool IsActive,
    int TotalSkus,
    int LowStockCount);

public sealed record UpsertWarehouseRequest(
    string Code,
    string Name,
    string AddressLine1,
    string City,
    string State,
    string PostalCode,
    string Country,
    string? ContactEmail,
    string? ContactPhone,
    bool IsActive = true);

public sealed record InventoryItemDto(
    Guid Id,
    Guid WarehouseId,
    string WarehouseName,
    Guid ProductId,
    string ProductName,
    string Sku,
    Guid? ProductVariantId,
    string? VariantName,
    int QuantityOnHand,
    int QuantityReserved,
    int QuantityAvailable,
    int ReorderLevel,
    bool IsLowStock,
    string? BinLocation,
    DateTimeOffset? UpdatedAt);

public sealed record AdjustInventoryRequest(
    Guid InventoryId,
    StockTransactionType TransactionType,
    int QuantityChange,
    string? Notes);

public sealed record AllocateInventoryRequest(
    Guid WarehouseId,
    Guid ProductId,
    Guid? ProductVariantId,
    int Quantity,
    int ReorderLevel = 10,
    string? BinLocation = null);

public sealed record StockTransactionDto(
    Guid Id,
    Guid InventoryId,
    string WarehouseName,
    string ProductName,
    string Sku,
    StockTransactionType TransactionType,
    int QuantityChange,
    int QuantityBefore,
    int QuantityAfter,
    string? ReferenceType,
    string? ReferenceId,
    string? Notes,
    DateTimeOffset CreatedAt,
    string? CreatedBy);

public sealed record CreateShipmentRequest(
    Guid OrderId,
    Guid WarehouseId,
    string CarrierName,
    DateTimeOffset? EstimatedDeliveryDate,
    decimal? ShippingCost,
    string? Notes);

public sealed record UpdateShipmentStatusRequest(
    ShipmentStatus Status,
    string Location,
    string Description);

public sealed record ShipmentTrackingDto(
    ShipmentStatus Status,
    string Location,
    string Description,
    DateTimeOffset EventTime);

public sealed record ShipmentDto(
    Guid Id,
    Guid OrderId,
    string OrderNumber,
    Guid WarehouseId,
    string WarehouseName,
    string TrackingNumber,
    string CarrierName,
    ShipmentStatus Status,
    DateTimeOffset? EstimatedDeliveryDate,
    DateTimeOffset? ShippedAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<ShipmentTrackingDto> TrackingEvents);

public sealed record CreateReturnRequest(
    Guid OrderId,
    string Reason,
    string? CustomerNotes,
    IReadOnlyList<CreateReturnItemInput> Items);

public sealed record CreateReturnItemInput(Guid OrderItemId, int Quantity, ReturnItemCondition Condition);

public sealed record ProcessReturnRequest(
    ReturnStatus Status,
    decimal? ApprovedRefundAmount,
    bool RestockItems,
    string? AdminNotes);

public sealed record ReturnItemDto(
    Guid Id,
    Guid OrderItemId,
    string ProductName,
    int Quantity,
    ReturnItemCondition Condition,
    decimal RefundAmount,
    bool RestockApproved);

public sealed record ReturnDto(
    Guid Id,
    string ReturnNumber,
    Guid OrderId,
    string OrderNumber,
    Guid UserId,
    string CustomerName,
    ReturnStatus Status,
    string Reason,
    decimal RequestedRefundAmount,
    decimal? ApprovedRefundAmount,
    string? RefundReference,
    DateTimeOffset CreatedAt,
    IReadOnlyList<ReturnItemDto> Items);

public sealed record RevenuePointDto(string Period, decimal Revenue, int Orders);
public sealed record TopProductDto(Guid ProductId, string Name, int UnitsSold, decimal Revenue);
public sealed record AdminDashboardDto(
    decimal TotalRevenue,
    decimal RevenueThisMonth,
    int TotalOrders,
    int PendingOrders,
    int TotalCustomers,
    int TotalProducts,
    int LowStockItems,
    int PendingReturns,
    IReadOnlyList<RevenuePointDto> RevenueSeries,
    IReadOnlyList<TopProductDto> TopProducts);

public sealed record OpsDashboardDto(
    int ActiveWarehouses,
    int TotalSkus,
    int LowStockCount,
    int OrdersToPack,
    int ActiveShipments,
    int PendingReturns);

public sealed record LowStockAlertDto(
    Guid InventoryId,
    Guid WarehouseId,
    string WarehouseName,
    Guid ProductId,
    string ProductName,
    string Sku,
    int QuantityAvailable,
    int ReorderLevel,
    string Severity,
    int SuggestedReorderQty);

public sealed record AdminUserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt);

public sealed record CreateAdminUserRequest(
    string Email,
    string Password,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles,
    bool IsActive = true);

public sealed record UpdateUserRolesRequest(
    IReadOnlyList<string> Roles,
    bool IsActive,
    string? FirstName = null,
    string? LastName = null,
    string? PhoneNumber = null);

public interface IOperationsService
{
    Task<IReadOnlyList<WarehouseDto>> GetWarehousesAsync(CancellationToken ct = default);
    Task<WarehouseDto> CreateWarehouseAsync(UpsertWarehouseRequest request, CancellationToken ct = default);
    Task<WarehouseDto> UpdateWarehouseAsync(Guid id, UpsertWarehouseRequest request, CancellationToken ct = default);

    Task<PagedResult<InventoryItemDto>> GetInventoryAsync(Guid? warehouseId, bool lowStockOnly, PaginationQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<LowStockAlertDto>> GetLowStockAlertsAsync(CancellationToken ct = default);
    Task<InventoryItemDto> AdjustInventoryAsync(AdjustInventoryRequest request, CancellationToken ct = default);
    Task<InventoryItemDto> AllocateInventoryAsync(AllocateInventoryRequest request, CancellationToken ct = default);
    Task<PagedResult<StockTransactionDto>> GetStockTransactionsAsync(Guid? inventoryId, PaginationQuery query, CancellationToken ct = default);

    Task<PagedResult<ShipmentDto>> GetShipmentsAsync(ShipmentStatus? status, PaginationQuery query, CancellationToken ct = default);
    Task<ShipmentDto> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken ct = default);
    Task<ShipmentDto> UpdateShipmentStatusAsync(Guid shipmentId, UpdateShipmentStatusRequest request, CancellationToken ct = default);
    Task<ShipmentDto?> TrackByOrderIdAsync(Guid orderId, CancellationToken ct = default);

    Task<ReturnDto> CreateReturnAsync(Guid userId, CreateReturnRequest request, CancellationToken ct = default);
    Task<PagedResult<ReturnDto>> GetMyReturnsAsync(Guid userId, PaginationQuery query, CancellationToken ct = default);
    Task<PagedResult<ReturnDto>> GetAllReturnsAsync(ReturnStatus? status, PaginationQuery query, CancellationToken ct = default);
    Task<ReturnDto> ProcessReturnAsync(Guid returnId, ProcessReturnRequest request, CancellationToken ct = default);

    Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken ct = default);
    Task<OpsDashboardDto> GetOpsDashboardAsync(CancellationToken ct = default);
    Task<PagedResult<AdminUserDto>> GetUsersAsync(string? role, PaginationQuery query, CancellationToken ct = default);
    Task<AdminUserDto> CreateUserAsync(CreateAdminUserRequest request, CancellationToken ct = default);
    Task<AdminUserDto> UpdateUserRolesAsync(Guid userId, UpdateUserRolesRequest request, CancellationToken ct = default);
    Task DeleteUserAsync(Guid userId, CancellationToken ct = default);
}

