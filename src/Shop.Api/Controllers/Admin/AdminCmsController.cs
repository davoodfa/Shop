using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/cms")]
public class AdminCmsController : ApiController
{
    private static readonly List<CmsPageAdminDto> _pages = new()
    {
        new("about-us", "درباره ما", "فروشگاه آنلاین ما با هدف ارائه کالای اصل و باکیفیت بنیان نهاده شده است.", true, DateTime.UtcNow),
        new("privacy-policy", "سیاست حفظ حریم خصوصی", "ما به حریم خصوصی کاربران نهایت احترام را می‌گذاریم.", true, DateTime.UtcNow),
        new("terms", "شرایط و قوانین استفاده", "استفاده از خدمات به معنای پذیرش کامل قوانین فروشگاه است.", true, DateTime.UtcNow),
        new("faq", "پرسش‌های متداول", "پاسخ به سوالات متداول خریداران درباره سفارش و ارسال.", true, DateTime.UtcNow)
    };

    [HttpGet("pages")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CmsPageAdminDto>>), StatusCodes.Status200OK)]
    public ActionResult GetPages()
    {
        return HandleResult(Result.Success((IReadOnlyList<CmsPageAdminDto>)_pages));
    }

    [HttpPut("pages/{slug}")]
    [ProducesResponseType(typeof(ApiResponse<CmsPageAdminDto>), StatusCodes.Status200OK)]
    public ActionResult UpdatePage(string slug, [FromBody] UpdateCmsPageRequestDto request)
    {
        var existing = _pages.FirstOrDefault(p => p.Slug.Equals(slug, StringComparison.OrdinalIgnoreCase));
        if (existing == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Page.NotFound", "Page not found.")));
        }

        _pages.Remove(existing);
        var updated = new CmsPageAdminDto(slug, request.Title, request.Content, request.IsPublished, DateTime.UtcNow);
        _pages.Add(updated);

        return HandleResult(Result.Success(updated));
    }
}

public record CmsPageAdminDto(
    string Slug,
    string Title,
    string Content,
    bool IsPublished,
    DateTime UpdatedAtUtc);

public record UpdateCmsPageRequestDto(
    string Title,
    string Content,
    bool IsPublished);
