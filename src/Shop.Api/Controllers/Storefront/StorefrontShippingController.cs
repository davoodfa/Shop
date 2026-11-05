using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Modules.Orders;
using Shop.Application.Modules.Shipping;

namespace Shop.Api.Controllers.Storefront;

public record CalculateShippingFeeRequestDto(
    Guid ShippingMethodId,
    AddressDto? Address,
    decimal Subtotal,
    decimal WeightKg = 0m);

[AllowAnonymous]
[Route("api/v1/storefront/shipping-methods")]
public class StorefrontShippingController : ApiController
{
    private readonly IShippingService _shippingService;

    public StorefrontShippingController(IShippingService shippingService)
    {
        _shippingService = shippingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ShippingMethodDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetShippingMethods(CancellationToken cancellationToken)
    {
        var result = await _shippingService.GetShippingMethodsAsync(includeInactive: false, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("calculate")]
    [ProducesResponseType(typeof(ApiResponse<decimal>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CalculateFee([FromBody] CalculateShippingFeeRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _shippingService.CalculateShippingFeeAsync(
            request.ShippingMethodId,
            request.Address,
            request.Subtotal,
            request.WeightKg,
            cancellationToken);

        return HandleResult(result);
    }
}
