using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin")]
[Route("api/v1/admin/settings")]
public class AdminSettingsController : ApiController
{
    private static StoreSettingsDto _currentSettings = new(
        StoreName: "فروشگاه آنلاین تخصصی",
        ContactEmail: "support@shop.local",
        ContactPhone: "021-88889999",
        Address: "تهران، خیابان ولیعصر، برج فناوری، طبقه ۴",
        Currency: "IRR",
        DefaultWarehouse: "انبار مرکزی تهران",
        TaxPercentage: 9.0m,
        FreeShippingThreshold: 2000000m);

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<StoreSettingsDto>), StatusCodes.Status200OK)]
    public ActionResult GetSettings()
    {
        return HandleResult(Result.Success(_currentSettings));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<StoreSettingsDto>), StatusCodes.Status200OK)]
    public ActionResult UpdateSettings([FromBody] StoreSettingsDto request)
    {
        _currentSettings = request;
        return HandleResult(Result.Success(_currentSettings));
    }
}

public record StoreSettingsDto(
    string StoreName,
    string ContactEmail,
    string ContactPhone,
    string Address,
    string Currency,
    string DefaultWarehouse,
    decimal TaxPercentage,
    decimal FreeShippingThreshold);
