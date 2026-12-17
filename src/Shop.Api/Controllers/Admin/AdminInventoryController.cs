using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Inventory;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/inventory")]
public class AdminInventoryController : ApiController
{
    private readonly IInventoryService _inventoryService;
    private readonly IValidator<CreateWarehouseRequestDto> _createWarehouseValidator;
    private readonly IValidator<UpdateWarehouseRequestDto> _updateWarehouseValidator;
    private readonly IValidator<StockReceiveRequestDto> _receiveStockValidator;
    private readonly IValidator<StockAdjustmentRequestDto> _adjustStockValidator;
    private readonly IValidator<StockMovementRequestDto> _movementValidator;

    public AdminInventoryController(
        IInventoryService inventoryService,
        IValidator<CreateWarehouseRequestDto> createWarehouseValidator,
        IValidator<UpdateWarehouseRequestDto> updateWarehouseValidator,
        IValidator<StockReceiveRequestDto> receiveStockValidator,
        IValidator<StockAdjustmentRequestDto> adjustStockValidator,
        IValidator<StockMovementRequestDto> movementValidator)
    {
        _inventoryService = inventoryService;
        _createWarehouseValidator = createWarehouseValidator;
        _updateWarehouseValidator = updateWarehouseValidator;
        _receiveStockValidator = receiveStockValidator;
        _adjustStockValidator = adjustStockValidator;
        _movementValidator = movementValidator;
    }

    #region Warehouses
    [HttpGet("warehouses")]
    [HasPermission(Permissions.Inventory.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<WarehouseDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetWarehouses([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetWarehousesAsync(includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("warehouses/{id:guid}")]
    [HasPermission(Permissions.Inventory.View)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetWarehouseById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetWarehouseByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("warehouses")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> CreateWarehouse([FromBody] CreateWarehouseRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createWarehouseValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _inventoryService.CreateWarehouseAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("warehouses/{id:guid}")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<WarehouseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateWarehouse(Guid id, [FromBody] UpdateWarehouseRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateWarehouseValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _inventoryService.UpdateWarehouseAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("warehouses/{id:guid}")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteWarehouse(Guid id, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.DeleteWarehouseAsync(id, cancellationToken);
        return HandleResult(result);
    }
    #endregion

    #region Stock
    [HttpGet("stocks")]
    [HttpGet("stock/items")]
    [HasPermission(Permissions.Inventory.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<AdminStockItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetStocks([FromQuery] AdminStockQueryFilter filter, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetStocksAsync(filter, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("sync-stocks")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<ActionResult> SyncStocks([FromQuery] Guid? warehouseId, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.EnsureAllVariantsHaveStockItemAsync(warehouseId, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("stock/{variantId:guid}")]
    [HasPermission(Permissions.Inventory.View)]
    [ProducesResponseType(typeof(ApiResponse<StockSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetStockSummary(Guid variantId, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetStockSummaryAsync(variantId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("stock/{variantId:guid}/receive")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<StockItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ReceiveStock(
        Guid variantId,
        [FromQuery] Guid? warehouseId,
        [FromBody] StockReceiveRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = await _receiveStockValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _inventoryService.ReceiveStockAsync(variantId, warehouseId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("stock/items/{stockItemId:guid}/adjust")]
    [HttpPost("stocks/{stockItemId:guid}/adjust")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<StockItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> AdjustStock(
        Guid stockItemId,
        [FromBody] StockAdjustmentRequestDto request,
        CancellationToken cancellationToken)
    {
        var validation = await _adjustStockValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _inventoryService.AdjustStockAsync(stockItemId, request, cancellationToken);
        return HandleResult(result);
    }
    #endregion

    #region Movements & Ledger
    [HttpPost("movements")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<StockMovementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateMovement([FromBody] StockMovementRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _movementValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _inventoryService.CreateStockMovementAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("movements/{id:guid}/complete")]
    [HasPermission(Permissions.Inventory.Manage)]
    [ProducesResponseType(typeof(ApiResponse<StockMovementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CompleteMovement(Guid id, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.CompleteStockMovementAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("ledger")]
    [HasPermission(Permissions.Inventory.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<StockLedgerEntryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetLedger(
        [FromQuery] Guid? productVariantId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _inventoryService.GetLedgerEntriesAsync(productVariantId, warehouseId, pageNumber, pageSize, cancellationToken);
        return HandleResult(result);
    }
    #endregion
}
