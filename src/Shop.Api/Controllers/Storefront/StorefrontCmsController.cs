using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Storefront;

[Route("api/v1/storefront/cms")]
public class StorefrontCmsController : ApiController
{
    private readonly ShopDbContext _context;

    public StorefrontCmsController(ShopDbContext context)
    {
        _context = context;
    }

    // 1. Get published CMS page by slug & language
    [HttpGet("pages/{slug}")]
    [ProducesResponseType(typeof(ApiResponse<StorefrontCmsPageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetPageBySlug(
        string slug,
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetSlug = slug.Trim().ToLowerInvariant();
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();

        var page = await _context.CmsPages
            .AsNoTracking()
            .Where(p => p.Slug == targetSlug && p.Language == targetLang && p.IsPublished)
            .Select(p => new StorefrontCmsPageDto(
                p.Id,
                p.Slug,
                p.Title,
                p.Content,
                p.Language,
                p.PublishedAtUtc,
                p.MetaTitle,
                p.MetaDescription,
                p.CanonicalUrl,
                p.RobotsNoIndex))
            .FirstOrDefaultAsync(cancellationToken);

        // Fallback to fa if requested language not found
        if (page == null && targetLang != "fa")
        {
            page = await _context.CmsPages
                .AsNoTracking()
                .Where(p => p.Slug == targetSlug && p.Language == "fa" && p.IsPublished)
                .Select(p => new StorefrontCmsPageDto(
                    p.Id,
                    p.Slug,
                    p.Title,
                    p.Content,
                    p.Language,
                    p.PublishedAtUtc,
                    p.MetaTitle,
                    p.MetaDescription,
                    p.CanonicalUrl,
                    p.RobotsNoIndex))
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (page == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Page.NotFound", $"Page '{slug}' was not found.")));
        }

        return HandleResult(Result.Success(page));
    }

    // 2. Get active banners by slot & language
    [HttpGet("banners")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StorefrontBannerDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetBanners(
        [FromQuery] string? slot = null,
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        var query = _context.Banners
            .AsNoTracking()
            .Where(b => b.IsActive && b.Language == targetLang)
            .Where(b => !b.StartDateUtc.HasValue || b.StartDateUtc.Value <= now)
            .Where(b => !b.EndDateUtc.HasValue || b.EndDateUtc.Value >= now);

        if (!string.IsNullOrWhiteSpace(slot))
        {
            var targetSlot = slot.Trim();
            query = query.Where(b => b.Slot == targetSlot);
        }

        var banners = await query
            .OrderBy(b => b.DisplayOrder)
            .Select(b => new StorefrontBannerDto(
                b.Id,
                b.Title,
                b.Subtitle,
                b.ImageUrl,
                b.LinkUrl,
                b.Slot,
                b.DisplayOrder,
                b.Language))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<StorefrontBannerDto>>(banners));
    }

    // 3. Get navigation menu tree by code & language
    [HttpGet("menus/{code}")]
    [ProducesResponseType(typeof(ApiResponse<StorefrontMenuDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetMenuByCode(
        string code,
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetCode = code.Trim().ToLowerInvariant();
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();

        var menu = await _context.Menus
            .AsNoTracking()
            .Include(m => m.Items)
            .Where(m => m.Code == targetCode && m.Language == targetLang && m.IsActive)
            .FirstOrDefaultAsync(cancellationToken);

        if (menu == null && targetLang != "fa")
        {
            menu = await _context.Menus
                .AsNoTracking()
                .Include(m => m.Items)
                .Where(m => m.Code == targetCode && m.Language == "fa" && m.IsActive)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (menu == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Menu.NotFound", $"Menu '{code}' was not found.")));
        }

        var activeItems = menu.Items
            .Where(i => i.IsActive && !i.IsDeleted)
            .OrderBy(i => i.DisplayOrder)
            .ToList();

        // Build tree: top-level items with their children
        var itemDtos = activeItems
            .Where(i => i.ParentId == null)
            .Select(i => MapMenuItemToDto(i, activeItems))
            .ToList();

        var dto = new StorefrontMenuDto(menu.Id, menu.Code, menu.Title, menu.Language, itemDtos);
        return HandleResult(Result.Success(dto));
    }

    private static StorefrontMenuItemDto MapMenuItemToDto(
        Shop.Domain.Modules.Cms.MenuItem item,
        List<Shop.Domain.Modules.Cms.MenuItem> allItems)
    {
        var children = allItems
            .Where(c => c.ParentId == item.Id)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => MapMenuItemToDto(c, allItems))
            .ToList();

        return new StorefrontMenuItemDto(
            item.Id,
            item.Title,
            item.Url,
            item.Icon,
            item.Target,
            item.DisplayOrder,
            children);
    }

    // 4. Get dynamic Home Page layout sections
    [HttpGet("home-layout")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StorefrontHomeSectionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetHomeLayout(
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();

        var sections = await _context.HomeSections
            .AsNoTracking()
            .Where(s => s.IsActive && s.Language == targetLang)
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new StorefrontHomeSectionDto(
                s.Id,
                s.SectionType,
                s.Title,
                s.Subtitle,
                s.ConfigJson,
                s.DisplayOrder))
            .ToListAsync(cancellationToken);

        // Fallback to fa if empty
        if (sections.Count == 0 && targetLang != "fa")
        {
            sections = await _context.HomeSections
                .AsNoTracking()
                .Where(s => s.IsActive && s.Language == "fa")
                .OrderBy(s => s.DisplayOrder)
                .Select(s => new StorefrontHomeSectionDto(
                    s.Id,
                    s.SectionType,
                    s.Title,
                    s.Subtitle,
                    s.ConfigJson,
                    s.DisplayOrder))
                .ToListAsync(cancellationToken);
        }

        return HandleResult(Result.Success<IReadOnlyList<StorefrontHomeSectionDto>>(sections));
    }

    // 5. Get published Landing Page by slug & language
    [HttpGet("landing-pages/{slug}")]
    [ProducesResponseType(typeof(ApiResponse<StorefrontLandingPageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetLandingPageBySlug(
        string slug,
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetSlug = slug.Trim().ToLowerInvariant();
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        var landing = await _context.LandingPages
            .AsNoTracking()
            .Where(l => l.Slug == targetSlug && l.Language == targetLang && l.IsPublished)
            .Where(l => !l.StartDateUtc.HasValue || l.StartDateUtc.Value <= now)
            .Where(l => !l.EndDateUtc.HasValue || l.EndDateUtc.Value >= now)
            .Select(l => new StorefrontLandingPageDto(
                l.Id,
                l.Slug,
                l.Title,
                l.Language,
                l.HeroTitle,
                l.HeroSubtitle,
                l.HeroImageUrl,
                l.CtaText,
                l.CtaUrl,
                l.CustomCss,
                l.ContentHtml,
                l.MetaTitle,
                l.MetaDescription,
                l.CanonicalUrl,
                l.RobotsNoIndex))
            .FirstOrDefaultAsync(cancellationToken);

        if (landing == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("LandingPage.NotFound", $"Landing page '{slug}' was not found.")));
        }

        return HandleResult(Result.Success(landing));
    }
}

// DTOs for Storefront CMS
public record StorefrontCmsPageDto(
    Guid Id,
    string Slug,
    string Title,
    string Content,
    string Language,
    DateTime? PublishedAtUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex);

public record StorefrontBannerDto(
    Guid Id,
    string Title,
    string? Subtitle,
    string ImageUrl,
    string? LinkUrl,
    string Slot,
    int DisplayOrder,
    string Language);

public record StorefrontMenuDto(
    Guid Id,
    string Code,
    string Title,
    string Language,
    IReadOnlyList<StorefrontMenuItemDto> Items);

public record StorefrontMenuItemDto(
    Guid Id,
    string Title,
    string Url,
    string? Icon,
    string Target,
    int DisplayOrder,
    IReadOnlyList<StorefrontMenuItemDto> Children);

public record StorefrontHomeSectionDto(
    Guid Id,
    string SectionType,
    string Title,
    string? Subtitle,
    string ConfigJson,
    int DisplayOrder);

public record StorefrontLandingPageDto(
    Guid Id,
    string Slug,
    string Title,
    string Language,
    string? HeroTitle,
    string? HeroSubtitle,
    string? HeroImageUrl,
    string? CtaText,
    string? CtaUrl,
    string? CustomCss,
    string ContentHtml,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex);
