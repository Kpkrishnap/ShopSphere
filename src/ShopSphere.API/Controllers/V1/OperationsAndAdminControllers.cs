using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopSphere.Application.Common.Models;
using ShopSphere.Application.Features.Enterprise;
using ShopSphere.Application.Features.Operations;
using ShopSphere.Domain.Constants;
using ShopSphere.Domain.Enums;

namespace ShopSphere.API.Controllers.V1;

[Authorize(Policy = PolicyNames.RequireInventoryAccess)]
[Route("api/v{version:apiVersion}/warehouses")]
public sealed class WarehousesController(IOperationsService opsService) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WarehouseDto>>>> GetAll(CancellationToken ct)
        => OkResponse(await opsService.GetWarehousesAsync(ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<WarehouseDto>>> Create([FromBody] UpsertWarehouseRequest request, CancellationToken ct)
        => CreatedResponse(await opsService.CreateWarehouseAsync(request, ct), "Warehouse created.");

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<WarehouseDto>>> Update(Guid id, [FromBody] UpsertWarehouseRequest request, CancellationToken ct)
        => OkResponse(await opsService.UpdateWarehouseAsync(id, request, ct), "Warehouse updated.");
}

[Authorize(Policy = PolicyNames.RequireInventoryAccess)]
[Route("api/v{version:apiVersion}/inventory")]
public sealed class InventoryController(IOperationsService opsService) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<InventoryItemDto>>>> Get([FromQuery] Guid? warehouseId, [FromQuery] bool lowStockOnly = false, [FromQuery] PaginationQuery? query = null, CancellationToken ct = default)
        => OkResponse(await opsService.GetInventoryAsync(warehouseId, lowStockOnly, query ?? new PaginationQuery(), ct));

    [HttpGet("low-stock-alerts")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LowStockAlertDto>>>> LowStockAlerts(CancellationToken ct)
        => OkResponse(await opsService.GetLowStockAlertsAsync(ct));

    [HttpPost("adjust")]
    public async Task<ActionResult<ApiResponse<InventoryItemDto>>> Adjust([FromBody] AdjustInventoryRequest request, CancellationToken ct)
        => OkResponse(await opsService.AdjustInventoryAsync(request, ct), "Inventory adjusted.");

    [HttpPost("allocate")]
    public async Task<ActionResult<ApiResponse<InventoryItemDto>>> Allocate([FromBody] AllocateInventoryRequest request, CancellationToken ct)
        => OkResponse(await opsService.AllocateInventoryAsync(request, ct), "Inventory allocated.");

    [HttpGet("transactions")]
    public async Task<ActionResult<ApiResponse<PagedResult<StockTransactionDto>>>> Transactions([FromQuery] Guid? inventoryId, [FromQuery] PaginationQuery? query = null, CancellationToken ct = default)
        => OkResponse(await opsService.GetStockTransactionsAsync(inventoryId, query ?? new PaginationQuery(), ct));
}

[Authorize]
[Route("api/v{version:apiVersion}/shipments")]
public sealed class ShipmentsController(IOperationsService opsService) : BaseApiController
{
    [Authorize(Policy = PolicyNames.RequireDeliveryAccess)]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ShipmentDto>>>> GetAll([FromQuery] ShipmentStatus? status, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await opsService.GetShipmentsAsync(status, query, ct));

    [Authorize(Policy = PolicyNames.RequireDeliveryAccess)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ShipmentDto>>> Create([FromBody] CreateShipmentRequest request, CancellationToken ct)
        => CreatedResponse(await opsService.CreateShipmentAsync(request, ct), "Shipment created.");

    [Authorize(Policy = PolicyNames.RequireDeliveryAccess)]
    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<ApiResponse<ShipmentDto>>> UpdateStatus(Guid id, [FromBody] UpdateShipmentStatusRequest request, CancellationToken ct)
        => OkResponse(await opsService.UpdateShipmentStatusAsync(id, request, ct), "Shipment status updated.");

    [HttpGet("track/{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<ShipmentDto?>>> Track(Guid orderId, CancellationToken ct)
        => OkResponse(await opsService.TrackByOrderIdAsync(orderId, ct));
}

[Authorize]
[Route("api/v{version:apiVersion}/returns")]
public sealed class ReturnsController(IOperationsService opsService) : BaseApiController
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ReturnDto>>> Create([FromBody] CreateReturnRequest request, CancellationToken ct)
        => CreatedResponse(await opsService.CreateReturnAsync(CurrentUserId, request, ct), "Return requested.");

    [HttpGet("my-returns")]
    public async Task<ActionResult<ApiResponse<PagedResult<ReturnDto>>>> MyReturns([FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await opsService.GetMyReturnsAsync(CurrentUserId, query, ct));

    [Authorize(Policy = PolicyNames.RequireOrderAccess)]
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ReturnDto>>>> GetAll([FromQuery] ReturnStatus? status, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await opsService.GetAllReturnsAsync(status, query, ct));

    [Authorize(Policy = PolicyNames.RequireOrderAccess)]
    [HttpPut("{id:guid}/process")]
    public async Task<ActionResult<ApiResponse<ReturnDto>>> Process(Guid id, [FromBody] ProcessReturnRequest request, CancellationToken ct)
        => OkResponse(await opsService.ProcessReturnAsync(id, request, ct), "Return updated.");
}

[Authorize(Policy = PolicyNames.RequireAdmin)]
[Route("api/v{version:apiVersion}/admin")]
public sealed class AdminController(
    IOperationsService opsService,
    IEnterpriseReportingService reportingService) : BaseApiController
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<AdminDashboardDto>>> Dashboard(CancellationToken ct)
        => OkResponse(await opsService.GetAdminDashboardAsync(ct));

    [HttpGet("users")]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminUserDto>>>> Users([FromQuery] string? role, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await opsService.GetUsersAsync(role, query, ct));

    [HttpPost("users")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> CreateUser([FromBody] CreateAdminUserRequest request, CancellationToken ct)
        => CreatedResponse(await opsService.CreateUserAsync(request, ct), "User created.");

    [HttpPut("users/{userId:guid}/roles")]
    public async Task<ActionResult<ApiResponse<AdminUserDto>>> UpdateRoles(Guid userId, [FromBody] UpdateUserRolesRequest request, CancellationToken ct)
        => OkResponse(await opsService.UpdateUserRolesAsync(userId, request, ct), "User updated.");

    [HttpDelete("users/{userId:guid}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteUser(Guid userId, CancellationToken ct)
    {
        await opsService.DeleteUserAsync(userId, ct);
        return OkResponse("User deleted.");
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<ApiResponse<PagedResult<AuditLogDto>>>> AuditLogs([FromQuery] string? entityName, [FromQuery] PaginationQuery query, CancellationToken ct)
        => OkResponse(await reportingService.GetAuditLogsAsync(entityName, query, ct));

    [HttpGet("reports/sales")]
    public async Task<ActionResult<ApiResponse<SalesReportDto>>> SalesReport(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken ct)
    {
        var start = from ?? DateTimeOffset.UtcNow.AddDays(-30);
        var end = to ?? DateTimeOffset.UtcNow;
        return OkResponse(await reportingService.GetSalesReportAsync(start, end, ct));
    }

    /// <summary>Uses IActionResult to stream RFC-4180 CSV order exports.</summary>
    [HttpGet("export/orders")]
    [Produces("text/csv")]
    public async Task<IActionResult> ExportOrdersCsv([FromQuery] DateTimeOffset? from, [FromQuery] DateTimeOffset? to, CancellationToken ct)
    {
        var csv = await reportingService.ExportOrdersCsvAsync(from, to, ct);
        return FileDownload(csv, "text/csv", $"shopsphere-orders-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    /// <summary>Uses IActionResult to stream RFC-4180 CSV product exports.</summary>
    [HttpGet("export/products")]
    [Produces("text/csv")]
    public async Task<IActionResult> ExportProductsCsv(CancellationToken ct)
    {
        var csv = await reportingService.ExportProductsCsvAsync(ct);
        return FileDownload(csv, "text/csv", $"shopsphere-products-{DateTime.UtcNow:yyyyMMdd}.csv");
    }
}

[Authorize(Policy = PolicyNames.RequireOperations)]
[Route("api/v{version:apiVersion}/manager")]
[Route("api/v{version:apiVersion}/fulfillment")]
[Route("api/v{version:apiVersion}/operations")]
public sealed class OperationsController(IOperationsService opsService) : BaseApiController
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<OpsDashboardDto>>> Dashboard(CancellationToken ct)
        => OkResponse(await opsService.GetOpsDashboardAsync(ct));
}
