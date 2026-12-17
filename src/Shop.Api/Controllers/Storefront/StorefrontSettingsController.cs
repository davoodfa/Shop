using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Modules.Bootstrap;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/settings")]
public class StorefrontSettingsController : ApiController
{
    private readonly IStoreSetupService _storeSetupService;

    public StorefrontSettingsController(IStoreSetupService storeSetupService)
    {
        _storeSetupService = storeSetupService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PublicStoreSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPublicSettings(CancellationToken cancellationToken)
    {
        var settings = await _storeSetupService.GetPublicSettingsAsync(cancellationToken);
        return Ok(new ApiResponse<PublicStoreSettingsDto>(true, settings));
    }
}
