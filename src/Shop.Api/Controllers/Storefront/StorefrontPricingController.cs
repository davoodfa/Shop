using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Modules.Pricing;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/pricing")]
public class StorefrontPricingController : ApiController
{
    private readonly IPricingService _pricingService;

    public StorefrontPricingController(IPricingService pricingService)
    {
        _pricingService = pricingService;
    }

    [HttpGet("{variantId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<CalculatedPriceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetCalculatedPrice(Guid variantId, CancellationToken cancellationToken)
    {
        var result = await _pricingService.CalculatePriceAsync(variantId, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("batch")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CalculatedPriceDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetBatchCalculatedPrices([FromBody] List<Guid> variantIds, CancellationToken cancellationToken)
    {
        var result = await _pricingService.CalculateBatchPricesAsync(variantIds, cancellationToken);
        return HandleResult(result);
    }
}
