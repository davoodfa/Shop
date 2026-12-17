using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Domain.Modules.Cms;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/cms")]
public class AdminCmsController : ApiController
{
    private readonly ShopDbContext _context;
    private readonly IWebHostEnvironment? _env;

    public AdminCmsController(ShopDbContext context, IWebHostEnvironment? env = null)
    {
        _context = context;
        _env = env;
    }

    // ==========================================
    // 1. Pages Management
    // ==========================================

    [HttpGet("pages")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminCmsPageDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPages(
        [FromQuery] string? lang = null,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.CmsPages.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(lang))
        {
            var targetLang = lang.Trim().ToLowerInvariant();
            query = query.Where(p => p.Language == targetLang);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(p => p.Title.ToLower().Contains(s) || p.Slug.ToLower().Contains(s));
        }

        var pages = await query
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new AdminCmsPageDto(
                p.Id,
                p.Slug,
                p.Title,
                p.Content,
                p.Language,
                p.IsPublished,
                p.PublishedAtUtc,
                p.MetaTitle,
                p.MetaDescription,
                p.CanonicalUrl,
                p.RobotsNoIndex,
                p.CreatedAtUtc,
                p.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminCmsPageDto>>(pages));
    }

    [HttpGet("pages/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminCmsPageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetPageById(Guid id, CancellationToken cancellationToken = default)
    {
        var page = await _context.CmsPages
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new AdminCmsPageDto(
                p.Id,
                p.Slug,
                p.Title,
                p.Content,
                p.Language,
                p.IsPublished,
                p.PublishedAtUtc,
                p.MetaTitle,
                p.MetaDescription,
                p.CanonicalUrl,
                p.RobotsNoIndex,
                p.CreatedAtUtc,
                p.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (page == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Page.NotFound", "Page not found.")));
        }

        return HandleResult(Result.Success(page));
    }

    [HttpPost("pages")]
    [ProducesResponseType(typeof(ApiResponse<AdminCmsPageDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreatePage([FromBody] CreateCmsPageRequestDto request, CancellationToken cancellationToken = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? "fa" : request.Language.Trim().ToLowerInvariant();

        var exists = await _context.CmsPages.AnyAsync(p => p.Slug == slug && p.Language == lang, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Page.SlugExists", $"A page with slug '{slug}' and language '{lang}' already exists.")));
        }

        var page = CmsPage.Create(
            slug,
            request.Title,
            request.Content,
            lang,
            request.IsPublished,
            request.MetaTitle,
            request.MetaDescription,
            request.CanonicalUrl,
            request.RobotsNoIndex);

        await _context.CmsPages.AddAsync(page, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminCmsPageDto(
            page.Id, page.Slug, page.Title, page.Content, page.Language,
            page.IsPublished, page.PublishedAtUtc, page.MetaTitle, page.MetaDescription,
            page.CanonicalUrl, page.RobotsNoIndex, page.CreatedAtUtc, page.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetPageById), new { id = page.Id }, new ApiResponse<AdminCmsPageDto>(true, dto));
    }

    [HttpPut("pages/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminCmsPageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdatePage(Guid id, [FromBody] UpdateCmsPageRequestDto request, CancellationToken cancellationToken = default)
    {
        var page = await _context.CmsPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Page.NotFound", "Page not found.")));
        }

        page.Update(
            request.Title,
            request.Content,
            request.MetaTitle,
            request.MetaDescription,
            request.CanonicalUrl,
            request.RobotsNoIndex,
            request.Language ?? page.Language);

        page.SetPublished(request.IsPublished);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminCmsPageDto(
            page.Id, page.Slug, page.Title, page.Content, page.Language,
            page.IsPublished, page.PublishedAtUtc, page.MetaTitle, page.MetaDescription,
            page.CanonicalUrl, page.RobotsNoIndex, page.CreatedAtUtc, page.UpdatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("pages/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeletePage(Guid id, CancellationToken cancellationToken = default)
    {
        var page = await _context.CmsPages.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (page == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Page.NotFound", "Page not found.")));
        }

        page.IsDeleted = true;
        page.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 2. Banners Management
    // ==========================================

    [HttpGet("banners")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminBannerDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetBanners(
        [FromQuery] string? slot = null,
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Banners.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(slot))
        {
            query = query.Where(b => b.Slot == slot.Trim());
        }

        if (!string.IsNullOrWhiteSpace(lang))
        {
            query = query.Where(b => b.Language == lang.Trim().ToLowerInvariant());
        }

        var banners = await query
            .OrderBy(b => b.DisplayOrder)
            .Select(b => new AdminBannerDto(
                b.Id,
                b.Title,
                b.Subtitle,
                b.ImageUrl,
                b.LinkUrl,
                b.Slot,
                b.DisplayOrder,
                b.StartDateUtc,
                b.EndDateUtc,
                b.IsActive,
                b.Language,
                b.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminBannerDto>>(banners));
    }

    [HttpPost("banners")]
    [ProducesResponseType(typeof(ApiResponse<AdminBannerDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateBanner([FromBody] CreateBannerRequestDto request, CancellationToken cancellationToken = default)
    {
        var banner = Banner.Create(
            request.Title,
            request.Subtitle,
            request.ImageUrl,
            request.LinkUrl,
            request.Slot,
            request.DisplayOrder,
            request.StartDateUtc,
            request.EndDateUtc,
            request.IsActive,
            request.Language ?? "fa");

        await _context.Banners.AddAsync(banner, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminBannerDto(
            banner.Id, banner.Title, banner.Subtitle, banner.ImageUrl, banner.LinkUrl,
            banner.Slot, banner.DisplayOrder, banner.StartDateUtc, banner.EndDateUtc,
            banner.IsActive, banner.Language, banner.CreatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpPut("banners/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminBannerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateBanner(Guid id, [FromBody] UpdateBannerRequestDto request, CancellationToken cancellationToken = default)
    {
        var banner = await _context.Banners.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Banner.NotFound", "Banner not found.")));
        }

        banner.Update(
            request.Title,
            request.Subtitle,
            request.ImageUrl,
            request.LinkUrl,
            request.Slot,
            request.DisplayOrder,
            request.StartDateUtc,
            request.EndDateUtc,
            request.IsActive,
            request.Language ?? banner.Language);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminBannerDto(
            banner.Id, banner.Title, banner.Subtitle, banner.ImageUrl, banner.LinkUrl,
            banner.Slot, banner.DisplayOrder, banner.StartDateUtc, banner.EndDateUtc,
            banner.IsActive, banner.Language, banner.CreatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("banners/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteBanner(Guid id, CancellationToken cancellationToken = default)
    {
        var banner = await _context.Banners.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Banner.NotFound", "Banner not found.")));
        }

        banner.IsDeleted = true;
        banner.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 3. Menus Management
    // ==========================================

    [HttpGet("menus")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminMenuDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetMenus(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Menu> query = _context.Menus
            .AsNoTracking()
            .Include(m => m.Items);

        if (!string.IsNullOrWhiteSpace(lang))
        {
            query = query.Where(m => m.Language == lang.Trim().ToLowerInvariant());
        }

        var menus = await query
            .OrderBy(m => m.Code)
            .Select(m => new AdminMenuDto(
                m.Id,
                m.Code,
                m.Title,
                m.Language,
                m.IsActive,
                m.Items.Where(i => !i.IsDeleted).OrderBy(i => i.DisplayOrder).Select(i => new AdminMenuItemDto(
                    i.Id,
                    i.ParentId,
                    i.Title,
                    i.Url,
                    i.Icon,
                    i.Target,
                    i.DisplayOrder,
                    i.IsActive)).ToList()))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminMenuDto>>(menus));
    }

    [HttpPost("menus")]
    [ProducesResponseType(typeof(ApiResponse<AdminMenuDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateMenu([FromBody] CreateMenuRequestDto request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToLowerInvariant();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? "fa" : request.Language.Trim().ToLowerInvariant();

        var exists = await _context.Menus.AnyAsync(m => m.Code == code && m.Language == lang, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Menu.CodeExists", $"Menu '{code}' already exists for language '{lang}'.")));
        }

        var menu = Menu.Create(code, request.Title, lang, request.IsActive);
        await _context.Menus.AddAsync(menu, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminMenuDto(menu.Id, menu.Code, menu.Title, menu.Language, menu.IsActive, new List<AdminMenuItemDto>());
        return HandleResult(Result.Success(dto));
    }

    [HttpPost("menus/{menuId:guid}/items")]
    [ProducesResponseType(typeof(ApiResponse<AdminMenuItemDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> AddMenuItem(Guid menuId, [FromBody] CreateMenuItemRequestDto request, CancellationToken cancellationToken = default)
    {
        var menu = await _context.Menus.Include(m => m.Items).FirstOrDefaultAsync(m => m.Id == menuId, cancellationToken);
        if (menu == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Menu.NotFound", "Menu not found.")));
        }

        var item = menu.AddItem(request.Title, request.Url, request.ParentId, request.Icon, request.Target ?? "_self", request.DisplayOrder);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminMenuItemDto(item.Id, item.ParentId, item.Title, item.Url, item.Icon, item.Target, item.DisplayOrder, item.IsActive);
        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("menus/items/{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteMenuItem(Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await _context.MenuItems.FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);
        if (item == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("MenuItem.NotFound", "Menu item not found.")));
        }

        item.IsDeleted = true;
        item.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 4. Home Sections Management
    // ==========================================

    [HttpGet("home-sections")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminHomeSectionDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetHomeSections(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.HomeSections.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(lang))
        {
            query = query.Where(s => s.Language == lang.Trim().ToLowerInvariant());
        }

        var sections = await query
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new AdminHomeSectionDto(
                s.Id,
                s.SectionType,
                s.Title,
                s.Subtitle,
                s.ConfigJson,
                s.DisplayOrder,
                s.IsActive,
                s.Language))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminHomeSectionDto>>(sections));
    }

    [HttpPost("home-sections")]
    [ProducesResponseType(typeof(ApiResponse<AdminHomeSectionDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateHomeSection([FromBody] CreateHomeSectionRequestDto request, CancellationToken cancellationToken = default)
    {
        var section = HomeSection.Create(
            request.SectionType,
            request.Title,
            request.Subtitle,
            request.ConfigJson ?? "{}",
            request.DisplayOrder,
            request.IsActive,
            request.Language ?? "fa");

        await _context.HomeSections.AddAsync(section, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminHomeSectionDto(
            section.Id, section.SectionType, section.Title, section.Subtitle,
            section.ConfigJson, section.DisplayOrder, section.IsActive, section.Language);

        return HandleResult(Result.Success(dto));
    }

    [HttpPut("home-sections/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminHomeSectionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateHomeSection(Guid id, [FromBody] UpdateHomeSectionRequestDto request, CancellationToken cancellationToken = default)
    {
        var section = await _context.HomeSections.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (section == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Section.NotFound", "Home section not found.")));
        }

        section.Update(
            request.SectionType,
            request.Title,
            request.Subtitle,
            request.ConfigJson ?? "{}",
            request.DisplayOrder,
            request.IsActive,
            request.Language ?? section.Language);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminHomeSectionDto(
            section.Id, section.SectionType, section.Title, section.Subtitle,
            section.ConfigJson, section.DisplayOrder, section.IsActive, section.Language);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("home-sections/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteHomeSection(Guid id, CancellationToken cancellationToken = default)
    {
        var section = await _context.HomeSections.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (section == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Section.NotFound", "Home section not found.")));
        }

        section.IsDeleted = true;
        section.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 5. Landing Pages Management
    // ==========================================

    [HttpGet("landing-pages")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminLandingPageDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetLandingPages(
        [FromQuery] string? lang = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.LandingPages.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(lang))
        {
            query = query.Where(l => l.Language == lang.Trim().ToLowerInvariant());
        }

        var landingPages = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Select(l => new AdminLandingPageDto(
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
                l.IsPublished,
                l.StartDateUtc,
                l.EndDateUtc,
                l.MetaTitle,
                l.MetaDescription,
                l.CanonicalUrl,
                l.RobotsNoIndex,
                l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return HandleResult(Result.Success<IReadOnlyList<AdminLandingPageDto>>(landingPages));
    }

    [HttpPost("landing-pages")]
    [ProducesResponseType(typeof(ApiResponse<AdminLandingPageDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateLandingPage([FromBody] CreateLandingPageRequestDto request, CancellationToken cancellationToken = default)
    {
        var slug = request.Slug.Trim().ToLowerInvariant();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? "fa" : request.Language.Trim().ToLowerInvariant();

        var exists = await _context.LandingPages.AnyAsync(l => l.Slug == slug && l.Language == lang, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("LandingPage.SlugExists", $"A landing page with slug '{slug}' and language '{lang}' already exists.")));
        }

        var landing = LandingPage.Create(
            slug,
            request.Title,
            lang,
            request.HeroTitle,
            request.HeroSubtitle,
            request.HeroImageUrl,
            request.CtaText,
            request.CtaUrl,
            request.CustomCss,
            request.ContentHtml ?? "",
            request.IsPublished,
            request.StartDateUtc,
            request.EndDateUtc,
            request.MetaTitle,
            request.MetaDescription,
            request.CanonicalUrl,
            request.RobotsNoIndex);

        await _context.LandingPages.AddAsync(landing, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminLandingPageDto(
            landing.Id, landing.Slug, landing.Title, landing.Language,
            landing.HeroTitle, landing.HeroSubtitle, landing.HeroImageUrl,
            landing.CtaText, landing.CtaUrl, landing.CustomCss, landing.ContentHtml,
            landing.IsPublished, landing.StartDateUtc, landing.EndDateUtc,
            landing.MetaTitle, landing.MetaDescription, landing.CanonicalUrl,
            landing.RobotsNoIndex, landing.CreatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("landing-pages/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteLandingPage(Guid id, CancellationToken cancellationToken = default)
    {
        var landing = await _context.LandingPages.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (landing == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("LandingPage.NotFound", "Landing page not found.")));
        }

        landing.IsDeleted = true;
        landing.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    // ==========================================
    // 6. Articles Management (مجله و مقالات)
    // ==========================================

    [HttpGet("articles")]
    [ProducesResponseType(typeof(ApiResponse<PagedList<AdminArticleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetArticles(
        [FromQuery] string? lang = null,
        [FromQuery] string? search = null,
        [FromQuery] string? category = null,
        [FromQuery] ArticleStatus? status = null,
        [FromQuery] string sortBy = "newest",
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.Articles.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(lang))
        {
            var targetLang = lang.Trim().ToLowerInvariant();
            query = query.Where(a => a.Language == targetLang);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(a => a.Title.ToLower().Contains(s) || a.Slug.ToLower().Contains(s) || a.Summary.ToLower().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            var cat = category.Trim();
            query = query.Where(a => a.Category == cat);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        query = sortBy.ToLowerInvariant() switch
        {
            "oldest" => query.OrderBy(a => a.CreatedAtUtc),
            "published" => query.OrderByDescending(a => a.PublishedAtUtc),
            "views" => query.OrderByDescending(a => a.ViewCount),
            "title" => query.OrderBy(a => a.Title),
            _ => query.OrderByDescending(a => a.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdminArticleDto(
                a.Id,
                a.Title,
                a.Slug,
                a.Summary,
                a.FeaturedImageUrl,
                a.ImageAlt,
                a.Category,
                a.Tags,
                a.Author,
                a.ReadingTimeMinutes,
                a.Status,
                a.PublishedAtUtc,
                a.MetaTitle,
                a.MetaDescription,
                a.CanonicalUrl,
                a.Language,
                a.ViewCount,
                a.CreatedAtUtc,
                a.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedList = new PagedList<AdminArticleDto>(items, totalCount, pageNumber, pageSize);
        return HandleResult(Result.Success(pagedList));
    }

    [HttpGet("articles/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminArticleDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetArticleById(Guid id, CancellationToken cancellationToken = default)
    {
        var article = await _context.Articles
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AdminArticleDetailDto(
                a.Id,
                a.Title,
                a.Slug,
                a.Summary,
                a.Content,
                a.FeaturedImageUrl,
                a.ImageAlt,
                a.Category,
                a.Tags,
                a.Author,
                a.ReadingTimeMinutes,
                a.Status,
                a.PublishedAtUtc,
                a.MetaTitle,
                a.MetaDescription,
                a.CanonicalUrl,
                a.Language,
                a.ViewCount,
                a.CreatedAtUtc,
                a.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (article == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Article.NotFound", "Article not found.")));
        }

        return HandleResult(Result.Success(article));
    }

    [HttpPost("articles")]
    [ProducesResponseType(typeof(ApiResponse<AdminArticleDetailDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateArticle([FromBody] CreateArticleRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Slug))
        {
            return HandleResult(Result.Failure(Error.Validation("Article.Invalid", "عنوان و شناسه یکتای مقاله الزامی است.")));
        }

        var slug = request.Slug.Trim().ToLowerInvariant();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? "fa" : request.Language.Trim().ToLowerInvariant();

        var exists = await _context.Articles.AnyAsync(a => a.Slug == slug && a.Language == lang, cancellationToken);
        if (exists)
        {
            return HandleResult(Result.Failure(Error.Conflict("Article.SlugExists", $"مقاله‌ای با شناسه «{slug}» در زبان «{lang}» از قبل ثبت شده است.")));
        }

        var sanitizedContent = HtmlSanitizerHelper.Sanitize(request.Content);

        var article = Article.Create(
            request.Title,
            slug,
            request.Summary,
            sanitizedContent,
            request.FeaturedImageUrl,
            request.ImageAlt,
            request.Category ?? "عمومی",
            request.Tags,
            request.Author ?? "تحریریه فروشگاه",
            request.ReadingTimeMinutes,
            request.Status,
            request.PublishedAtUtc,
            request.MetaTitle,
            request.MetaDescription,
            request.CanonicalUrl,
            lang);

        await _context.Articles.AddAsync(article, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminArticleDetailDto(
            article.Id,
            article.Title,
            article.Slug,
            article.Summary,
            article.Content,
            article.FeaturedImageUrl,
            article.ImageAlt,
            article.Category,
            article.Tags,
            article.Author,
            article.ReadingTimeMinutes,
            article.Status,
            article.PublishedAtUtc,
            article.MetaTitle,
            article.MetaDescription,
            article.CanonicalUrl,
            article.Language,
            article.ViewCount,
            article.CreatedAtUtc,
            article.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetArticleById), new { id = article.Id }, new ApiResponse<AdminArticleDetailDto>(true, dto));
    }

    [HttpPut("articles/{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminArticleDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateArticle(Guid id, [FromBody] UpdateArticleRequestDto request, CancellationToken cancellationToken = default)
    {
        var article = await _context.Articles.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (article == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Article.NotFound", "Article not found.")));
        }

        var newSlug = request.Slug.Trim().ToLowerInvariant();
        var lang = string.IsNullOrWhiteSpace(request.Language) ? article.Language : request.Language.Trim().ToLowerInvariant();

        if (article.Slug != newSlug || article.Language != lang)
        {
            var exists = await _context.Articles.AnyAsync(a => a.Id != id && a.Slug == newSlug && a.Language == lang, cancellationToken);
            if (exists)
            {
                return HandleResult(Result.Failure(Error.Conflict("Article.SlugExists", $"مقاله‌ای با شناسه «{newSlug}» در زبان «{lang}» از قبل ثبت شده است.")));
            }
        }

        var sanitizedContent = HtmlSanitizerHelper.Sanitize(request.Content);

        article.Update(
            request.Title,
            newSlug,
            request.Summary,
            sanitizedContent,
            request.FeaturedImageUrl,
            request.ImageAlt,
            request.Category ?? "عمومی",
            request.Tags,
            request.Author ?? "تحریریه فروشگاه",
            request.ReadingTimeMinutes,
            request.Status,
            request.PublishedAtUtc,
            request.MetaTitle,
            request.MetaDescription,
            request.CanonicalUrl,
            lang);

        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminArticleDetailDto(
            article.Id,
            article.Title,
            article.Slug,
            article.Summary,
            article.Content,
            article.FeaturedImageUrl,
            article.ImageAlt,
            article.Category,
            article.Tags,
            article.Author,
            article.ReadingTimeMinutes,
            article.Status,
            article.PublishedAtUtc,
            article.MetaTitle,
            article.MetaDescription,
            article.CanonicalUrl,
            article.Language,
            article.ViewCount,
            article.CreatedAtUtc,
            article.UpdatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("articles/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteArticle(Guid id, CancellationToken cancellationToken = default)
    {
        var article = await _context.Articles.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (article == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Article.NotFound", "Article not found.")));
        }

        article.IsDeleted = true;
        article.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return HandleResult(Result.Success());
    }

    [HttpPatch("articles/{id:guid}/status")]
    [ProducesResponseType(typeof(ApiResponse<AdminArticleDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> SetArticleStatus(Guid id, [FromBody] SetArticleStatusRequestDto request, CancellationToken cancellationToken = default)
    {
        var article = await _context.Articles.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (article == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Article.NotFound", "Article not found.")));
        }

        article.SetStatus(request.Status, request.PublishedAtUtc);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminArticleDetailDto(
            article.Id,
            article.Title,
            article.Slug,
            article.Summary,
            article.Content,
            article.FeaturedImageUrl,
            article.ImageAlt,
            article.Category,
            article.Tags,
            article.Author,
            article.ReadingTimeMinutes,
            article.Status,
            article.PublishedAtUtc,
            article.MetaTitle,
            article.MetaDescription,
            article.CanonicalUrl,
            article.Language,
            article.ViewCount,
            article.CreatedAtUtc,
            article.UpdatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpPost("articles/upload-image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<ArticleImageUploadResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UploadArticleImage(IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return HandleResult(Result.Failure(Error.Validation("File", "فایلی برای آپلود انتخاب نشده است.")));
        }

        const long maxSizeBytes = 15 * 1024 * 1024;
        if (file.Length > maxSizeBytes)
        {
            return HandleResult(Result.Failure(Error.Validation("File", "حجم فایل بیش از حد مجاز است (حداکثر ۱۵ مگابایت).")));
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !MediaSecurityHelper.IsAllowedExtension(extension))
        {
            return HandleResult(Result.Failure(Error.Validation("File", "پسوند فایل مجاز نیست.")));
        }

        extension = extension.ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            !file.ContentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
            !MediaSecurityHelper.IsMimeTypeConsistentWithExtension(file.ContentType, extension))
        {
            return HandleResult(Result.Failure(Error.Validation("File", "محتوای فایل با نوع اعلام‌شده سازگار نیست.")));
        }

        using var stream = file.OpenReadStream();
        var buffer = new byte[Math.Min(1024, file.Length)];
        await stream.ReadExactlyAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        stream.Position = 0;

        if (!MediaSecurityHelper.ValidateMagicBytes(buffer, extension))
        {
            return HandleResult(Result.Failure(Error.Validation("File", "محتوای فایل با نوع اعلام‌شده سازگار نیست.")));
        }

        var safeFileName = $"art_{Guid.NewGuid():N}{extension}";
        var relativeUrl = $"/uploads/articles/{safeFileName}";

        var webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var targetDir = Path.Combine(webRoot, "uploads", "articles");

        try
        {
            Directory.CreateDirectory(targetDir);
            var filePath = Path.Combine(targetDir, safeFileName);

            if (extension == ".svg")
            {
                using var reader = new StreamReader(stream);
                var svgText = await reader.ReadToEndAsync(cancellationToken);
                var cleanSvg = MediaSecurityHelper.SanitizeSvg(svgText);
                await System.IO.File.WriteAllTextAsync(filePath, cleanSvg, cancellationToken);
            }
            else
            {
                using var fileStream = new FileStream(filePath, FileMode.Create);
                await stream.CopyToAsync(fileStream, cancellationToken);
            }

            // Also sync to storefront public directory if running in development
            try
            {
                var storefrontDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "storefront", "public", "uploads", "articles"));
                if (Directory.Exists(Path.GetDirectoryName(storefrontDir)))
                {
                    Directory.CreateDirectory(storefrontDir);
                    var sfPath = Path.Combine(storefrontDir, safeFileName);
                    System.IO.File.Copy(filePath, sfPath, true);
                }
            }
            catch { }
        }
        catch (UnauthorizedAccessException)
        {
            return HandleResult(Result.Failure(Error.Failure("Storage.AccessDenied", "دسترسی به فضای ذخیره‌سازی امکان‌پذیر نیست.")));
        }
        catch (IOException)
        {
            return HandleResult(Result.Failure(Error.Failure("Storage.Error", "خطای داخلی سرور هنگام ذخیره فایل رخ داد.")));
        }
        catch (Exception)
        {
            return HandleResult(Result.Failure(Error.Failure("Storage.Unexpected", "خطای داخلی سرور هنگام ذخیره فایل رخ داد.")));
        }

        return HandleResult(Result.Success(new ArticleImageUploadResponseDto(relativeUrl, safeFileName)));
    }
}

// Request and Response DTOs
public record AdminCmsPageDto(
    Guid Id,
    string Slug,
    string Title,
    string Content,
    string Language,
    bool IsPublished,
    DateTime? PublishedAtUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public record CreateCmsPageRequestDto(
    string Slug,
    string Title,
    string Content,
    string? Language,
    bool IsPublished,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex);

public record UpdateCmsPageRequestDto(
    string Title,
    string Content,
    string? Language,
    bool IsPublished,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex);

public record AdminBannerDto(
    Guid Id,
    string Title,
    string? Subtitle,
    string ImageUrl,
    string? LinkUrl,
    string Slot,
    int DisplayOrder,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive,
    string Language,
    DateTime CreatedAtUtc);

public record CreateBannerRequestDto(
    string Title,
    string? Subtitle,
    string ImageUrl,
    string? LinkUrl,
    string Slot,
    int DisplayOrder,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive,
    string? Language);

public record UpdateBannerRequestDto(
    string Title,
    string? Subtitle,
    string ImageUrl,
    string? LinkUrl,
    string Slot,
    int DisplayOrder,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    bool IsActive,
    string? Language);

public record AdminMenuDto(
    Guid Id,
    string Code,
    string Title,
    string Language,
    bool IsActive,
    IReadOnlyList<AdminMenuItemDto> Items);

public record AdminMenuItemDto(
    Guid Id,
    Guid? ParentId,
    string Title,
    string Url,
    string? Icon,
    string Target,
    int DisplayOrder,
    bool IsActive);

public record CreateMenuRequestDto(
    string Code,
    string Title,
    string? Language,
    bool IsActive);

public record CreateMenuItemRequestDto(
    string Title,
    string Url,
    Guid? ParentId,
    string? Icon,
    string? Target,
    int DisplayOrder);

public record AdminHomeSectionDto(
    Guid Id,
    string SectionType,
    string Title,
    string? Subtitle,
    string ConfigJson,
    int DisplayOrder,
    bool IsActive,
    string Language);

public record CreateHomeSectionRequestDto(
    string SectionType,
    string Title,
    string? Subtitle,
    string? ConfigJson,
    int DisplayOrder,
    bool IsActive,
    string? Language);

public record UpdateHomeSectionRequestDto(
    string SectionType,
    string Title,
    string? Subtitle,
    string? ConfigJson,
    int DisplayOrder,
    bool IsActive,
    string? Language);

public record AdminLandingPageDto(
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
    bool IsPublished,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex,
    DateTime CreatedAtUtc);

public record CreateLandingPageRequestDto(
    string Slug,
    string Title,
    string? Language,
    string? HeroTitle,
    string? HeroSubtitle,
    string? HeroImageUrl,
    string? CtaText,
    string? CtaUrl,
    string? CustomCss,
    string? ContentHtml,
    bool IsPublished,
    DateTime? StartDateUtc,
    DateTime? EndDateUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    bool RobotsNoIndex);

public record AdminArticleDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string? FeaturedImageUrl,
    string? ImageAlt,
    string Category,
    string? Tags,
    string Author,
    int ReadingTimeMinutes,
    ArticleStatus Status,
    DateTime? PublishedAtUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    string Language,
    int ViewCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public record AdminArticleDetailDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string Content,
    string? FeaturedImageUrl,
    string? ImageAlt,
    string Category,
    string? Tags,
    string Author,
    int ReadingTimeMinutes,
    ArticleStatus Status,
    DateTime? PublishedAtUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    string Language,
    int ViewCount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public record CreateArticleRequestDto(
    string Title,
    string Slug,
    string Summary,
    string Content,
    string? FeaturedImageUrl,
    string? ImageAlt,
    string? Category,
    string? Tags,
    string? Author,
    int ReadingTimeMinutes,
    ArticleStatus Status,
    DateTime? PublishedAtUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    string? Language);

public record UpdateArticleRequestDto(
    string Title,
    string Slug,
    string Summary,
    string Content,
    string? FeaturedImageUrl,
    string? ImageAlt,
    string? Category,
    string? Tags,
    string? Author,
    int ReadingTimeMinutes,
    ArticleStatus Status,
    DateTime? PublishedAtUtc,
    string? MetaTitle,
    string? MetaDescription,
    string? CanonicalUrl,
    string? Language);

public record SetArticleStatusRequestDto(
    ArticleStatus Status,
    DateTime? PublishedAtUtc);

public record ArticleImageUploadResponseDto(
    string Url,
    string FileName);
