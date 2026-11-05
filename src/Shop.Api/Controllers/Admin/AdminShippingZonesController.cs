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
[Route("api/v1/admin/shipping")]
public class AdminShippingZonesController : ApiController
{
    private readonly IShippingService _shippingService;
    private readonly IValidator<CreateShippingZoneRequestDto> _createZoneValidator;
    private readonly IValidator<UpdateShippingZoneRequestDto> _updateZoneValidator;
    private readonly IValidator<CreateShippingRateRequestDto> _createRateValidator;
    private readonly IValidator<UpdateShippingRateRequestDto> _updateRateValidator;

    public AdminShippingZonesController(
        IShippingService shippingService,
        IValidator<CreateShippingZoneRequestDto> createZoneValidator,
        IValidator<UpdateShippingZoneRequestDto> updateZoneValidator,
        IValidator<CreateShippingRateRequestDto> createRateValidator,
        IValidator<UpdateShippingRateRequestDto> updateRateValidator)
    {
        _shippingService = shippingService;
        _createZoneValidator = createZoneValidator;
        _updateZoneValidator = updateZoneValidator;
        _createRateValidator = createRateValidator;
        _updateRateValidator = updateRateValidator;
    }

    #region Zones
    [HttpGet("zones")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ShippingZoneDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetZones([FromQuery] bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        var result = await _shippingService.GetShippingZonesAsync(includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("zones/{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingZoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetZoneById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.GetShippingZoneByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("zones")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingZoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateZone([FromBody] CreateShippingZoneRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createZoneValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _shippingService.CreateShippingZoneAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("zones/{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingZoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateZone(Guid id, [FromBody] UpdateShippingZoneRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateZoneValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _shippingService.UpdateShippingZoneAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("zones/{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteZone(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.DeleteShippingZoneAsync(id, cancellationToken);
        return HandleResult(result);
    }
    #endregion

    #region Rates
    [HttpGet("rates")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ShippingRateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetRates(
        [FromQuery] Guid? shippingMethodId,
        [FromQuery] bool includeInactive = true,
        CancellationToken cancellationToken = default)
    {
        var result = await _shippingService.GetShippingRatesAsync(shippingMethodId, includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("rates/{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetRateById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.GetShippingRateByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("rates")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> CreateRate([FromBody] CreateShippingRateRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createRateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _shippingService.CreateShippingRateAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("rates/{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ShippingRateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateRate(Guid id, [FromBody] UpdateShippingRateRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateRateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _shippingService.UpdateShippingRateAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("rates/{id:guid}")]
    [HasPermission(Permissions.Shipping.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteRate(Guid id, CancellationToken cancellationToken)
    {
        var result = await _shippingService.DeleteShippingRateAsync(id, cancellationToken);
        return HandleResult(result);
    }
    #endregion
}
