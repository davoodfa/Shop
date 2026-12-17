using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Bootstrap;
using Shop.Domain.Modules.Seo;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/seo")]
public class AdminSeoController : ApiController
{
    private readonly ShopDbContext _context;
    private readonly IStoreSetupService _storeSetupService;

    public AdminSeoController(ShopDbContext context, IStoreSetupService storeSetupService)
    {
        _context = context;
        _storeSetupService = storeSetupService;
    }

    // ==========================================
    // 1. Global SEO Settings
    // ==========================================

    [HttpGet("settings")]
    [ProducesResponseType(typeof(ApiResponse<SeoGlobalSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSeoSettings(CancellationToken cancellationToken = default)
    {
        var pub = await _storeSetupService.GetPublicSettingsAsync(cancellationToken);
        var siteTitle = pub.SiteTitle ?? pub.StoreName;
        var globalTemplate = await _context.SeoTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.EntityType == "Global" && t.Language == "fa", cancellationToken);

        var dto = new SeoGlobalSettingsDto(
            SiteTitle: siteTitle,
            TitleTemplate: globalTemplate?.TitlePattern ?? $"%s | {siteTitle}",
            DefaultMetaDescription: pub.MetaDescription ?? "پلتفرم جامع خرید آنلاین انواع کالای اصل با ارسال اکسپرس و تضمین بازگشت وجه.",
            CanonicalDomain: pub.CanonicalDomain ?? "http://localhost:3000",
            RobotsIndexEnabled: true,
            SitemapAutoUpdate: true);

        return HandleResult(Result.Success(dto));
    }

    [HttpPut("settings")]
    [ProducesResponseType(typeof(ApiResponse<SeoGlobalSettingsDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateSeoSettings([FromBody] SeoGlobalSettingsDto request, CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? Guid.Empty.ToString();
        var seoPayload = JsonSerializer.SerializeToElement(new StoreSeoConfig(
            SiteTitle: request.SiteTitle,
            MetaDescription: request.DefaultMetaDescription,
            DefaultKeywords: null,
            CanonicalDomain: request.CanonicalDomain));

        await _storeSetupService.SaveStepDataAsync(8, seoPayload, userId, cancellationToken);
        return HandleResult(Result.Success(request));
    }

    // ==========================================
    // 2. Redirects Management
    // ==========================================

    [HttpGet("redirects")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminRedirectDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetRedirects(
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.UrlRedirects.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            query = query.Where(r => r.SourcePath.ToLower().Contains(s) || r.TargetPath.ToLower().Contains(s));
        }

        var redirects = await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new AdminRedirectDto(
                r.Id,
                r.SourcePath,
                r.TargetPath,
                r.StatusCode,
                r.IsActive,
                r.HitsCount,
                r.LastAccessedAtUtc,
                r.Notes,
                r.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminRedirectDto>>(redirects));
    }

    [HttpPost("redirects")]
    [ProducesResponseType(typeof(ApiResponse<AdminRedirectDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateRedirect([FromBody] CreateRedirectRequestDto request, CancellationToken cancellationToken = default)
    {
        var sourcePath = request.SourcePath.Trim().ToLowerInvariant();
        if (!sourcePath.StartsWith("/")) sourcePath = "/" + sourcePath;

        var exists = await _context.UrlRedirects.AnyAsync(r => r.SourcePath == sourcePath, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Redirect.SourceExists", $"Redirect for source '{sourcePath}' already exists.")));
        }

        var redirect = UrlRedirect.Create(
            sourcePath,
            request.TargetPath,
            request.StatusCode,
            request.IsActive,
            request.Notes);

        await _context.UrlRedirects.AddAsync(redirect, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminRedirectDto(
            redirect.Id, redirect.SourcePath, redirect.TargetPath, redirect.StatusCode,
            redirect.IsActive, redirect.HitsCount, redirect.LastAccessedAtUtc, redirect.Notes, redirect.CreatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpPut("redirects/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminRedirectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateRedirect(Guid id, [FromBody] UpdateRedirectRequestDto request, CancellationToken cancellationToken = default)
    {
        var redirect = await _context.UrlRedirects.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (redirect == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Redirect.NotFound", "Redirect not found.")));
        }

        redirect.Update(
            request.SourcePath,
            request.TargetPath,
            request.StatusCode,
            request.IsActive,
            request.Notes);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminRedirectDto(
            redirect.Id, redirect.SourcePath, redirect.TargetPath, redirect.StatusCode,
            redirect.IsActive, redirect.HitsCount, redirect.LastAccessedAtUtc, redirect.Notes, redirect.CreatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("redirects/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteRedirect(Guid id, CancellationToken cancellationToken = default)
    {
        var redirect = await _context.UrlRedirects.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (redirect == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Redirect.NotFound", "Redirect not found.")));
        }

        redirect.IsDeleted = true;
        redirect.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 3. SEO Templates
    // ==========================================

    [HttpGet("templates")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminSeoTemplateDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetTemplates(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SeoTemplates.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(lang))
        {
            query = query.Where(t => t.Language == lang.Trim().ToLowerInvariant());
        }

        var templates = await query
            .OrderBy(t => t.EntityType)
            .Select(t => new AdminSeoTemplateDto(
                t.Id,
                t.EntityType,
                t.TitlePattern,
                t.DescriptionPattern,
                t.KeywordsPattern,
                t.OgImagePattern,
                t.Language,
                t.IsActive))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminSeoTemplateDto>>(templates));
    }

    [HttpPost("templates")]
    [ProducesResponseType(typeof(ApiResponse<AdminSeoTemplateDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateTemplate([FromBody] CreateSeoTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        var entityType = request.EntityType.Trim();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? "fa" : request.Language.Trim().ToLowerInvariant();

        var exists = await _context.SeoTemplates.AnyAsync(t => t.EntityType == entityType && t.Language == lang, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Template.Exists", $"Template for '{entityType}' in '{lang}' already exists.")));
        }

        var template = SeoTemplate.Create(
            entityType,
            request.TitlePattern,
            request.DescriptionPattern,
            request.KeywordsPattern,
            request.OgImagePattern,
            lang,
            request.IsActive);

        await _context.SeoTemplates.AddAsync(template, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminSeoTemplateDto(
            template.Id, template.EntityType, template.TitlePattern, template.DescriptionPattern,
            template.KeywordsPattern, template.OgImagePattern, template.Language, template.IsActive);

        return HandleResult(Result.Success(dto));
    }

    [HttpPut("templates/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminSeoTemplateDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateTemplate(Guid id, [FromBody] UpdateSeoTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        var template = await _context.SeoTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Template.NotFound", "Template not found.")));
        }

        template.Update(
            request.EntityType,
            request.TitlePattern,
            request.DescriptionPattern,
            request.KeywordsPattern,
            request.OgImagePattern,
            request.Language ?? template.Language,
            request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminSeoTemplateDto(
            template.Id, template.EntityType, template.TitlePattern, template.DescriptionPattern,
            template.KeywordsPattern, template.OgImagePattern, template.Language, template.IsActive);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("templates/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteTemplate(Guid id, CancellationToken cancellationToken = default)
    {
        var template = await _context.SeoTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Template.NotFound", "Template not found.")));
        }

        template.IsDeleted = true;
        template.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 4. Sitemap Entries Management
    // ==========================================

    [HttpGet("sitemap/entries")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminSitemapEntryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetSitemapEntries(CancellationToken cancellationToken = default)
    {
        var entries = await _context.SitemapEntries
            .AsNoTracking()
            .OrderByDescending(s => s.Priority)
            .Select(s => new AdminSitemapEntryDto(
                s.Id,
                s.Url,
                s.Priority,
                s.ChangeFrequency,
                s.LastModifiedUtc,
                s.IsActive,
                s.IsCustom))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminSitemapEntryDto>>(entries));
    }

    [HttpPost("sitemap/entries")]
    [ProducesResponseType(typeof(ApiResponse<AdminSitemapEntryDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateSitemapEntry([FromBody] CreateSitemapEntryRequestDto request, CancellationToken cancellationToken = default)
    {
        var url = request.Url.Trim();
        var exists = await _context.SitemapEntries.AnyAsync(s => s.Url == url, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Sitemap.UrlExists", $"Sitemap entry for '{url}' already exists.")));
        }

        var entry = SitemapEntry.Create(url, request.Priority, request.ChangeFrequency, request.IsActive, true);
        await _context.SitemapEntries.AddAsync(entry, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminSitemapEntryDto(entry.Id, entry.Url, entry.Priority, entry.ChangeFrequency, entry.LastModifiedUtc, entry.IsActive, entry.IsCustom);
        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("sitemap/entries/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteSitemapEntry(Guid id, CancellationToken cancellationToken = default)
    {
        var entry = await _context.SitemapEntries.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (entry == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Sitemap.NotFound", "Sitemap entry not found.")));
        }

        entry.IsDeleted = true;
        entry.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 5. Route Metadata Overrides
    // ==========================================

    [HttpGet("metadata")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminMetadataDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetMetadataOverrides(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.SeoMetadata.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(lang))
        {
            query = query.Where(m => m.Language == lang.Trim().ToLowerInvariant());
        }

        var list = await query
            .OrderBy(m => m.RoutePattern)
            .Select(m => new AdminMetadataDto(
                m.Id,
                m.RoutePattern,
                m.Title,
                m.Description,
                m.Keywords,
                m.OgTitle,
                m.OgDescription,
                m.OgImage,
                m.CanonicalUrl,
                m.Robots,
                m.Language,
                m.IsActive))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminMetadataDto>>(list));
    }

    [HttpPost("metadata")]
    [ProducesResponseType(typeof(ApiResponse<AdminMetadataDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateMetadataOverride([FromBody] CreateMetadataRequestDto request, CancellationToken cancellationToken = default)
    {
        var route = request.RoutePattern.Trim().ToLowerInvariant();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? "fa" : request.Language.Trim().ToLowerInvariant();

        var exists = await _context.SeoMetadata.AnyAsync(m => m.RoutePattern == route && m.Language == lang, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Metadata.Exists", $"Metadata override for route '{route}' in '{lang}' already exists.")));
        }

        var meta = SeoMetadata.Create(
            route,
            request.Title,
            request.Description,
            request.Keywords,
            request.OgTitle,
            request.OgDescription,
            request.OgImage,
            request.CanonicalUrl,
            request.Robots ?? "index, follow",
            lang,
            request.IsActive);

        await _context.SeoMetadata.AddAsync(meta, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminMetadataDto(
            meta.Id, meta.RoutePattern, meta.Title, meta.Description, meta.Keywords,
            meta.OgTitle, meta.OgDescription, meta.OgImage, meta.CanonicalUrl,
            meta.Robots, meta.Language, meta.IsActive);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("metadata/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteMetadataOverride(Guid id, CancellationToken cancellationToken = default)
    {
        var meta = await _context.SeoMetadata.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (meta == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Metadata.NotFound", "Metadata override not found.")));
        }

        meta.IsDeleted = true;
        meta.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }
}

// Request and Response DTOs
public record SeoGlobalSettingsDto(
    string SiteTitle,
    string TitleTemplate,
    string DefaultMetaDescription,
    string CanonicalDomain,
    bool RobotsIndexEnabled,
    bool SitemapAutoUpdate);

public record AdminRedirectDto(
    Guid Id,
    string SourcePath,
    string TargetPath,
    int StatusCode,
    bool IsActive,
    long HitsCount,
    DateTime? LastAccessedAtUtc,
    string? Notes,
    DateTime CreatedAtUtc);

public record CreateRedirectRequestDto(
    string SourcePath,
    string TargetPath,
    int StatusCode,
    bool IsActive,
    string? Notes);

public record UpdateRedirectRequestDto(
    string SourcePath,
    string TargetPath,
    int StatusCode,
    bool IsActive,
    string? Notes);

public record AdminSeoTemplateDto(
    Guid Id,
    string EntityType,
    string TitlePattern,
    string DescriptionPattern,
    string? KeywordsPattern,
    string? OgImagePattern,
    string Language,
    bool IsActive);

public record CreateSeoTemplateRequestDto(
    string EntityType,
    string TitlePattern,
    string DescriptionPattern,
    string? KeywordsPattern,
    string? OgImagePattern,
    string? Language,
    bool IsActive);

public record UpdateSeoTemplateRequestDto(
    string EntityType,
    string TitlePattern,
    string DescriptionPattern,
    string? KeywordsPattern,
    string? OgImagePattern,
    string? Language,
    bool IsActive);

public record AdminSitemapEntryDto(
    Guid Id,
    string Url,
    decimal Priority,
    string ChangeFrequency,
    DateTime LastModifiedUtc,
    bool IsActive,
    bool IsCustom);

public record CreateSitemapEntryRequestDto(
    string Url,
    decimal Priority,
    string ChangeFrequency,
    bool IsActive);

public record AdminMetadataDto(
    Guid Id,
    string RoutePattern,
    string Title,
    string Description,
    string? Keywords,
    string? OgTitle,
    string? OgDescription,
    string? OgImage,
    string? CanonicalUrl,
    string Robots,
    string Language,
    bool IsActive);

public record CreateMetadataRequestDto(
    string RoutePattern,
    string Title,
    string Description,
    string? Keywords,
    string? OgTitle,
    string? OgDescription,
    string? OgImage,
    string? CanonicalUrl,
    string? Robots,
    string? Language,
    bool IsActive);
