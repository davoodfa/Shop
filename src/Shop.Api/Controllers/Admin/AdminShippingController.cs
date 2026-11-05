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
[Route("api/v1/admin/shipping/methods")]
public class AdminShippingController : ApiController
{
    private readonly IShippingService _shippingService;
    private readonly IValidator<CreateShippingMethodRequestDto> _createValidator;
    private readonly IValidator<UpdateShippingMethodRequestDto> _updateValidator;

    public AdminShippingController(
        IShippingService shippingService,
        IValidator<CreateShippingMethodRequestDto> createValidator,
        IValidator<UpdateShippingMethodRequestDto> updateValidator)
    {
        _shippingService = shippingService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ShippingMethodDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetShippingMethods([FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        var result = await _shippingService.GetShippingMethodsAsync(includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingMethodDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetShippingMethodById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.GetShippingMethodByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingMethodDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateShippingMethod([FromBody] CreateShippingMethodRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Failed", validation.Errors[0].ErrorMessage)));
        }

        var result = await _shippingService.CreateShippingMethodAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingMethodDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateShippingMethod(Guid id, [FromBody] UpdateShippingMethodRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return HandleResult(Result.Failure(Error.Validation("Validation.Failed", validation.Errors[0].ErrorMessage)));
        }

        var result = await _shippingService.UpdateShippingMethodAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteShippingMethod(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.DeleteShippingMethodAsync(id, cancellationToken);
        return HandleResult(result);
    }
}
