using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Bootstrap;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Storefront;

[Route("api/v1/storefront/seo")]
public class StorefrontSeoController : ApiController
{
    private readonly ShopDbContext _context;
    private readonly IStoreSetupService _storeSetupService;

    public StorefrontSeoController(ShopDbContext context, IStoreSetupService storeSetupService)
    {
        _context = context;
        _storeSetupService = storeSetupService;
    }

    // 1. Resolve metadata for specific route
    [HttpGet("metadata")]
    [ProducesResponseType(typeof(ApiResponse<StorefrontSeoMetadataDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetMetadata(
        [FromQuery] string path,
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetPath = NormalizePath(path);
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();

        var meta = await _context.SeoMetadata
            .AsNoTracking()
            .Where(m => m.RoutePattern == targetPath && m.Language == targetLang && m.IsActive)
            .Select(m => new StorefrontSeoMetadataDto(
                m.RoutePattern,
                m.Title,
                m.Description,
                m.Keywords,
                m.OgTitle,
                m.OgDescription,
                m.OgImage,
                m.CanonicalUrl,
                m.Robots,
                m.Language))
            .FirstOrDefaultAsync(cancellationToken);

        if (meta == null)
        {
            // Default global fallback from persisted store settings / template
            var pubSettings = await _storeSetupService.GetPublicSettingsAsync(cancellationToken);
            var fallbackTitle = !string.IsNullOrWhiteSpace(pubSettings.SiteTitle) ? pubSettings.SiteTitle : pubSettings.StoreName;
            var fallbackDesc = !string.IsNullOrWhiteSpace(pubSettings.MetaDescription)
                ? pubSettings.MetaDescription
                : "خرید آنلاین انواع کالای اصل با ارسال سریع و ضمانت بازگشت وجه";

            var globalTemplate = await _context.SeoTemplates
                .AsNoTracking()
                .Where(t => t.EntityType == "Global" && t.Language == targetLang && t.IsActive)
                .FirstOrDefaultAsync(cancellationToken);

            var title = globalTemplate?.TitlePattern.Replace("{Title}", fallbackTitle) ?? fallbackTitle;
            var desc = globalTemplate?.DescriptionPattern.Replace("{Description}", fallbackDesc) ?? fallbackDesc;

            meta = new StorefrontSeoMetadataDto(
                targetPath,
                title,
                desc,
                globalTemplate?.KeywordsPattern,
                title,
                desc,
                null,
                null,
                "index, follow",
                targetLang);
        }

        return HandleResult(Result.Success(meta));
    }

    // 2. Get SEO Templates for dynamic generation (Product, Category, Page, etc.)
    [HttpGet("templates")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StorefrontSeoTemplateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetTemplates(
        [FromQuery] string lang = "fa",
        CancellationToken cancellationToken = default)
    {
        var targetLang = string.IsNullOrWhiteSpace(lang) ? "fa" : lang.Trim().ToLowerInvariant();

        var templates = await _context.SeoTemplates
            .AsNoTracking()
            .Where(t => t.IsActive && t.Language == targetLang)
            .Select(t => new StorefrontSeoTemplateDto(
                t.EntityType,
                t.TitlePattern,
                t.DescriptionPattern,
                t.KeywordsPattern,
                t.OgImagePattern,
                t.Language))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<StorefrontSeoTemplateDto>>(templates));
    }

    // 3. Resolve URL redirect
    [HttpGet("redirects/resolve")]
    [ProducesResponseType(typeof(ApiResponse<StorefrontRedirectDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ResolveRedirect(
        [FromQuery] string path,
        CancellationToken cancellationToken = default)
    {
        var targetPath = NormalizePath(path);

        var redirect = await _context.UrlRedirects
            .Where(r => r.SourcePath == targetPath && r.IsActive)
            .FirstOrDefaultAsync(cancellationToken);

        if (redirect == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Redirect.NotFound", "No redirect found for the specified path.")));
        }

        // Increment hit count
        redirect.RecordHit(DateTime.UtcNow);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new StorefrontRedirectDto(redirect.SourcePath, redirect.TargetPath, redirect.StatusCode);
        return HandleResult(Result.Success(dto));
    }

    // 4. Dynamic comprehensive sitemap generator feed
    [HttpGet("sitemap")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<StorefrontSitemapItemDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSitemapItems(CancellationToken cancellationToken = default)
    {
        var items = new List<StorefrontSitemapItemDto>();

        // 1. Static / Custom entries from database
        var customEntries = await _context.SitemapEntries
            .AsNoTracking()
            .Where(s => s.IsActive)
            .Select(s => new StorefrontSitemapItemDto(
                s.Url,
                s.Priority,
                s.ChangeFrequency,
                s.LastModifiedUtc))
            .ToListAsync(cancellationToken);
        items.AddRange(customEntries);

        // 2. Published CMS Pages
        var cmsPages = await _context.CmsPages
            .AsNoTracking()
            .Where(p => p.IsPublished && !p.RobotsNoIndex)
            .Select(p => new StorefrontSitemapItemDto(
                $"/page/{p.Slug}",
                0.7m,
                "monthly",
                p.UpdatedAtUtc ?? p.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        items.AddRange(cmsPages);

        // 3. Magazine & Published Articles
        items.Add(new StorefrontSitemapItemDto("/blog", 0.85m, "daily", DateTime.UtcNow));

        var now = DateTime.UtcNow;
        var articles = await _context.Articles
            .AsNoTracking()
            .Where(a => a.Status == Shop.Domain.Modules.Cms.ArticleStatus.Published && (!a.PublishedAtUtc.HasValue || a.PublishedAtUtc <= now))
            .Select(a => new StorefrontSitemapItemDto(
                $"/blog/{a.Slug}",
                0.8m,
                "weekly",
                a.UpdatedAtUtc ?? a.PublishedAtUtc ?? a.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        items.AddRange(articles);

        // 4. Published Landing Pages
        var landingPages = await _context.LandingPages
            .AsNoTracking()
            .Where(l => l.IsPublished && !l.RobotsNoIndex)
            .Select(l => new StorefrontSitemapItemDto(
                $"/landing/{l.Slug}",
                0.8m,
                "weekly",
                l.UpdatedAtUtc ?? l.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        items.AddRange(landingPages);

        // 4. Active Categories
        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new StorefrontSitemapItemDto(
                $"/c/{c.Slug}",
                0.85m,
                "weekly",
                c.LastModifiedAtUtc ?? c.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        items.AddRange(categories);

        // 5. Active Published Products
        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.Status == Shop.Domain.Modules.Catalog.ProductStatus.Published)
            .Select(p => new StorefrontSitemapItemDto(
                $"/p/{p.Slug}",
                0.9m,
                "daily",
                p.LastModifiedAtUtc ?? p.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        items.AddRange(products);

        // Distinct by URL keeping highest priority
        var distinctItems = items
            .GroupBy(i => i.Url.ToLowerInvariant())
            .Select(g => g.OrderByDescending(x => x.Priority).First())
            .OrderByDescending(x => x.Priority)
            .ToList();

        return HandleResult(Result.Success<IReadOnlyList<StorefrontSitemapItemDto>>(distinctItems));
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "/";
        var trimmed = path.Trim();
        if (!trimmed.StartsWith("/"))
        {
            trimmed = "/" + trimmed;
        }
        if (trimmed.Length > 1 && trimmed.EndsWith("/"))
        {
            trimmed = trimmed.TrimEnd('/');
        }
        return trimmed.ToLowerInvariant();
    }
}

public record StorefrontSeoMetadataDto(
    string RoutePattern,
    string Title,
    string Description,
    string? Keywords,
    string? OgTitle,
    string? OgDescription,
    string? OgImage,
    string? CanonicalUrl,
    string Robots,
    string Language);

public record StorefrontSeoTemplateDto(
    string EntityType,
    string TitlePattern,
    string DescriptionPattern,
    string? KeywordsPattern,
    string? OgImagePattern,
    string Language);

public record StorefrontRedirectDto(
    string SourcePath,
    string TargetPath,
    int StatusCode);

public record StorefrontSitemapItemDto(
    string Url,
    decimal Priority,
    string ChangeFrequency,
    DateTime LastModifiedUtc);
