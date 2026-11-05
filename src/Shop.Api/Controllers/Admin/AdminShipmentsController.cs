using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Shipping;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/shipments")]
public class AdminShipmentsController : ApiController
{
    private readonly IShippingService _shippingService;
    private readonly IValidator<CreateShipmentRequestDto> _createShipmentValidator;

    public AdminShipmentsController(
        IShippingService shippingService,
        IValidator<CreateShipmentRequestDto> createShipmentValidator)
    {
        _shippingService = shippingService;
        _createShipmentValidator = createShipmentValidator;
    }

    [HttpPost]
    [HasPermission(Permissions.Orders.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CreateShipment([FromBody] CreateShipmentRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createShipmentValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _shippingService.CreateShipmentAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Orders.View)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetShipmentById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.GetShipmentByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("order/{orderId:guid}")]
    [HasPermission(Permissions.Orders.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ShipmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetShipmentsByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var result = await _shippingService.GetShipmentsByOrderIdAsync(orderId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/status")]
    [HasPermission(Permissions.Orders.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShipmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateShipmentStatus(Guid id, [FromBody] UpdateShipmentStatusRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _shippingService.UpdateShipmentStatusAsync(id, request, cancellationToken);
        return HandleResult(result);
    }
}
