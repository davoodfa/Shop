using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Inventory;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/inventory")]
public class StorefrontInventoryController : ApiController
{
    private readonly IInventoryService _inventoryService;
    private readonly IValidator<StockReservationRequestDto> _reservationValidator;

    public StorefrontInventoryController(
        IInventoryService inventoryService,
        IValidator<StockReservationRequestDto> reservationValidator)
    {
        _inventoryService = inventoryService;
        _reservationValidator = reservationValidator;
    }

    [HttpGet("{variantId:guid}/availability")]
    [ProducesResponseType(typeof(ApiResponse<StockSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetAvailability(Guid variantId, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.GetStockSummaryAsync(variantId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("reservations")]
    [ProducesResponseType(typeof(ApiResponse<StockReservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ReserveStock([FromBody] StockReservationRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _reservationValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _inventoryService.ReserveStockAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("reservations/{reservationId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ReleaseReservation(Guid reservationId, CancellationToken cancellationToken)
    {
        var result = await _inventoryService.ReleaseReservationAsync(reservationId, cancellationToken);
        return HandleResult(result);
    }
}
