using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Modules.Shipping;

namespace Shop.Api.Controllers.Storefront;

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
}
