using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/seo")]
public class AdminSeoController : ApiController
{
    private static SeoSettingsDto _seoSettings = new(
        SiteTitle: "فروشگاه اینترنتی مدرن",
        TitleTemplate: "%s | فروشگاه اینترنتی مدرن",
        DefaultMetaDescription: "پلتفرم جامع خرید آنلاین انواع کالای اصل با ارسال اکسپرس و تضمین بازگشت وجه.",
        CanonicalDomain: "http://localhost:3000",
        RobotsIndexEnabled: true,
        SitemapAutoUpdate: true);

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<SeoSettingsDto>), StatusCodes.Status200OK)]
    public ActionResult GetSeoSettings()
    {
        return HandleResult(Result.Success(_seoSettings));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<SeoSettingsDto>), StatusCodes.Status200OK)]
    public ActionResult UpdateSeoSettings([FromBody] SeoSettingsDto request)
    {
        _seoSettings = request;
        return HandleResult(Result.Success(_seoSettings));
    }
}

public record SeoSettingsDto(
    string SiteTitle,
    string TitleTemplate,
    string DefaultMetaDescription,
    string CanonicalDomain,
    bool RobotsIndexEnabled,
    bool SitemapAutoUpdate);
