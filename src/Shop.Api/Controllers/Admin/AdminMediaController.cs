using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Domain.Modules.Cms;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize(Roles = "SuperAdmin,StoreAdmin,ContentManager")]
[Route("api/v1/admin/media")]
public class AdminMediaController : ApiController
{
    private readonly ShopDbContext _context;
    private readonly IWebHostEnvironment? _env;
    private readonly ILogger<AdminMediaController> _logger;

    public AdminMediaController(
        ShopDbContext context,
        IWebHostEnvironment? env = null,
        ILogger<AdminMediaController>? logger = null)
    {
        _context = context;
        _env = env;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<AdminMediaController>.Instance;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedList<AdminMediaDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetMedia(
        [FromQuery] string? search = null,
        [FromQuery] string? type = null,
        [FromQuery] string? folder = null,
        [FromQuery] string sortBy = "newest",
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 24,
        CancellationToken cancellationToken = default)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.MediaAssets.AsNoTracking().Where(m => !m.IsDeleted);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(m => m.FileName.ToLower().Contains(s) ||
                                     (m.Title != null && m.Title.ToLower().Contains(s)) ||
                                     (m.AltText != null && m.AltText.ToLower().Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            var t = type.Trim().ToLowerInvariant();
            if (t == "image")
            {
                query = query.Where(m => m.ContentType.StartsWith("image/"));
            }
            else if (t == "document")
            {
                query = query.Where(m => !m.ContentType.StartsWith("image/"));
            }
        }

        if (!string.IsNullOrWhiteSpace(folder) && folder != "all")
        {
            var f = folder.Trim().ToLowerInvariant();
            query = query.Where(m => m.Folder == f);
        }

        query = sortBy.ToLowerInvariant() switch
        {
            "oldest" => query.OrderBy(m => m.CreatedAtUtc),
            "size-desc" => query.OrderByDescending(m => m.FileSize),
            "size-asc" => query.OrderBy(m => m.FileSize),
            "name" => query.OrderBy(m => m.FileName),
            _ => query.OrderByDescending(m => m.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new AdminMediaDto(
                m.Id,
                m.FileName,
                m.StorageFileName,
                m.FileUrl,
                m.ContentType,
                m.FileSize,
                m.Width,
                m.Height,
                m.AltText,
                m.Title,
                m.Folder,
                m.CreatedAtUtc,
                m.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        var pagedList = new PagedList<AdminMediaDto>(items, totalCount, pageNumber, pageSize);
        return HandleResult(Result.Success(pagedList));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminMediaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetMediaById(Guid id, CancellationToken cancellationToken = default)
    {
        var media = await _context.MediaAssets
            .AsNoTracking()
            .Where(m => m.Id == id && !m.IsDeleted)
            .Select(m => new AdminMediaDto(
                m.Id,
                m.FileName,
                m.StorageFileName,
                m.FileUrl,
                m.ContentType,
                m.FileSize,
                m.Width,
                m.Height,
                m.AltText,
                m.Title,
                m.Folder,
                m.CreatedAtUtc,
                m.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (media == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Media.NotFound", "فایل رسانه مورد نظر یافت نشد.")));
        }

        return HandleResult(Result.Success(media));
    }

    [HttpGet("{id:guid}/usage")]
    [ProducesResponseType(typeof(ApiResponse<MediaUsageReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetMediaUsage(Guid id, CancellationToken cancellationToken = default)
    {
        var media = await _context.MediaAssets.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (media == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Media.NotFound", "فایل رسانه مورد نظر یافت نشد.")));
        }

        var report = await CheckMediaUsageAsync(media.FileUrl, cancellationToken);
        return HandleResult(Result.Success(report));
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 20 * 1024 * 1024)]
    [ProducesResponseType(typeof(ApiResponse<AdminMediaDto>), StatusCodes.Status201Created)]
    public async Task<ActionResult> UploadMedia(
        IFormFile file,
        [FromForm] string? folder = "general",
        [FromForm] string? title = null,
        [FromForm] string? altText = null,
        CancellationToken cancellationToken = default)
    {
        if (file == null || file.Length == 0)
        {
            return HandleResult(Result.Failure(Error.Validation("File", "فایلی برای آپلود انتخاب نشده است.")));
        }

        // Limit size: 15MB
        const long maxSizeBytes = 15 * 1024 * 1024;
        if (file.Length > maxSizeBytes)
        {
            return HandleResult(Result.Failure(Error.Validation("File", "حجم فایل بیش از حد مجاز است (حداکثر ۱۵ مگابایت).")));
        }

        var rawExt = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(rawExt) || !MediaSecurityHelper.IsAllowedExtension(rawExt))
        {
            return HandleResult(Result.Failure(Error.Validation("File", "پسوند فایل مجاز نیست.")));
        }

        rawExt = rawExt.ToLowerInvariant();

        // Check MIME type consistency if ContentType is sent
        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            !file.ContentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
            !MediaSecurityHelper.IsMimeTypeConsistentWithExtension(file.ContentType, rawExt))
        {
            return HandleResult(Result.Failure(Error.Validation("File", "محتوای فایل با نوع اعلام‌شده سازگار نیست.")));
        }

        // Magic bytes validation
        using var stream = file.OpenReadStream();
        var buffer = new byte[Math.Min(1024, file.Length)];
        await stream.ReadExactlyAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        stream.Position = 0;

        if (!MediaSecurityHelper.ValidateMagicBytes(buffer, rawExt))
        {
            return HandleResult(Result.Failure(Error.Validation("File", "محتوای فایل با نوع اعلام‌شده سازگار نیست.")));
        }

        var targetFolder = string.IsNullOrWhiteSpace(folder) ? "general" : folder.Trim().ToLowerInvariant();
        targetFolder = RegexReplaceInvalidFolderName(targetFolder);

        var safeStorageName = MediaSecurityHelper.GetSafeStorageFileName(file.FileName);
        var relativeUrl = $"/uploads/{targetFolder}/{safeStorageName}";

        var webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var targetDir = Path.Combine(webRoot, "uploads", targetFolder);

        try
        {
            Directory.CreateDirectory(targetDir);
            var physicalPath = Path.Combine(targetDir, safeStorageName);

            if (rawExt == ".svg")
            {
                // Sanitize SVG text
                using var reader = new StreamReader(stream);
                var svgText = await reader.ReadToEndAsync(cancellationToken);
                var cleanSvg = MediaSecurityHelper.SanitizeSvg(svgText);
                await System.IO.File.WriteAllTextAsync(physicalPath, cleanSvg, cancellationToken);
            }
            else
            {
                using var fileStream = new FileStream(physicalPath, FileMode.Create);
                await stream.CopyToAsync(fileStream, cancellationToken);
            }

            // Sync to storefront if exists
            try
            {
                var storefrontDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "storefront", "public", "uploads", targetFolder));
                if (Directory.Exists(Path.GetDirectoryName(storefrontDir)))
                {
                    Directory.CreateDirectory(storefrontDir);
                    var sfPath = Path.Combine(storefrontDir, safeStorageName);
                    System.IO.File.Copy(physicalPath, sfPath, true);
                }
            }
            catch (Exception syncEx)
            {
                _logger.LogWarning(syncEx, "Failed to sync uploaded file to storefront directory.");
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Storage permission denied while saving uploaded file '{FileName}'.", file.FileName);
            return HandleResult(Result.Failure(Error.Failure("Storage.AccessDenied", "دسترسی به فضای ذخیره‌سازی امکان‌پذیر نیست.")));
        }
        catch (IOException ex)
        {
            _logger.LogError(ex, "IO error while saving uploaded file '{FileName}'.", file.FileName);
            return HandleResult(Result.Failure(Error.Failure("Storage.Error", "خطای داخلی سرور هنگام ذخیره فایل رخ داد.")));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while saving uploaded file '{FileName}'.", file.FileName);
            return HandleResult(Result.Failure(Error.Failure("Storage.Unexpected", "خطای داخلی سرور هنگام ذخیره فایل رخ داد.")));
        }

        var contentType = file.ContentType;
        if (string.IsNullOrWhiteSpace(contentType))
        {
            contentType = rawExt switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".svg" => "image/svg+xml",
                ".pdf" => "application/pdf",
                _ => "application/octet-stream"
            };
        }

        var mediaAsset = MediaAsset.Create(
            file.FileName,
            safeStorageName,
            relativeUrl,
            contentType,
            file.Length,
            width: null,
            height: null,
            altText: altText,
            title: title,
            folder: targetFolder);

        await _context.MediaAssets.AddAsync(mediaAsset, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminMediaDto(
            mediaAsset.Id,
            mediaAsset.FileName,
            mediaAsset.StorageFileName,
            mediaAsset.FileUrl,
            mediaAsset.ContentType,
            mediaAsset.FileSize,
            mediaAsset.Width,
            mediaAsset.Height,
            mediaAsset.AltText,
            mediaAsset.Title,
            mediaAsset.Folder,
            mediaAsset.CreatedAtUtc,
            mediaAsset.UpdatedAtUtc);

        return CreatedAtAction(nameof(GetMediaById), new { id = mediaAsset.Id }, new ApiResponse<AdminMediaDto>(true, dto));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<AdminMediaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateMediaMetadata(Guid id, [FromBody] UpdateMediaMetadataRequestDto request, CancellationToken cancellationToken = default)
    {
        var media = await _context.MediaAssets.FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted, cancellationToken);
        if (media == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Media.NotFound", "فایل رسانه مورد نظر یافت نشد.")));
        }

        media.UpdateMetadata(request.Title, request.AltText);
        await _context.SaveChangesAsync(cancellationToken);

        var dto = new AdminMediaDto(
            media.Id,
            media.FileName,
            media.StorageFileName,
            media.FileUrl,
            media.ContentType,
            media.FileSize,
            media.Width,
            media.Height,
            media.AltText,
            media.Title,
            media.Folder,
            media.CreatedAtUtc,
            media.UpdatedAtUtc);

        return HandleResult(Result.Success(dto));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteMedia(Guid id, CancellationToken cancellationToken = default)
    {
        var media = await _context.MediaAssets.FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted, cancellationToken);
        if (media == null)
        {
            return HandleResult(Result.Failure(Error.NotFound("Media.NotFound", "فایل رسانه مورد نظر یافت نشد.")));
        }

        // Prevent deletion if referenced in content
        var usage = await CheckMediaUsageAsync(media.FileUrl, cancellationToken);
        if (usage.TotalUsages > 0)
        {
            var summary = string.Join("، ", usage.Usages.Select(u => $"{u.Type}: {u.Title}"));
            return HandleResult(Result.Failure(Error.Conflict(
                "Media.InUse",
                $"این فایل رسانه در {usage.TotalUsages} بخش از فروشگاه در حال استفاده است ({summary}) و امکان حذف آن وجود ندارد.")));
        }

        media.IsDeleted = true;
        media.DeletedAtUtc = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        // Remove physical file safely
        try
        {
            var webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var targetDir = Path.Combine(webRoot, "uploads", media.Folder);
            var filePath = Path.Combine(targetDir, media.StorageFileName);
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
        catch { }

        return HandleResult(Result.Success());
    }

    private async Task<MediaUsageReportDto> CheckMediaUsageAsync(string fileUrl, CancellationToken cancellationToken)
    {
        var usages = new List<MediaUsageItemDto>();

        // Check Banners
        var banners = await _context.Banners
            .AsNoTracking()
            .Where(b => !b.IsDeleted && b.ImageUrl == fileUrl)
            .Select(b => new MediaUsageItemDto("بنر", b.Title, $"/cms?tab=banners&id={b.Id}"))
            .ToListAsync(cancellationToken);
        usages.AddRange(banners);

        // Check Articles
        var articles = await _context.Articles
            .AsNoTracking()
            .Where(a => !a.IsDeleted && (a.FeaturedImageUrl == fileUrl || a.Content.Contains(fileUrl)))
            .Select(a => new MediaUsageItemDto("مقاله مجله", a.Title, $"/articles?id={a.Id}"))
            .ToListAsync(cancellationToken);
        usages.AddRange(articles);

        // Check CMS Pages
        var pages = await _context.CmsPages
            .AsNoTracking()
            .Where(p => !p.IsDeleted && p.Content.Contains(fileUrl))
            .Select(p => new MediaUsageItemDto("صفحه محتوا", p.Title, $"/cms?tab=pages&id={p.Id}"))
            .ToListAsync(cancellationToken);
        usages.AddRange(pages);

        // Check Home Sections
        var sections = await _context.HomeSections
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.ConfigJson.Contains(fileUrl))
            .Select(s => new MediaUsageItemDto("سکشن صفحه اصلی", s.Title, $"/cms?tab=home&id={s.Id}"))
            .ToListAsync(cancellationToken);
        usages.AddRange(sections);

        // Check Landing Pages
        var landings = await _context.LandingPages
            .AsNoTracking()
            .Where(l => !l.IsDeleted && (l.HeroImageUrl == fileUrl || l.ContentHtml.Contains(fileUrl)))
            .Select(l => new MediaUsageItemDto("صفحه فرود", l.Title, $"/cms?tab=landing&id={l.Id}"))
            .ToListAsync(cancellationToken);
        usages.AddRange(landings);

        // Check Product Images
        var productImages = await _context.ProductImages
            .AsNoTracking()
            .Include(pi => pi.Product)
            .Where(pi => pi.Url == fileUrl)
            .Select(pi => new MediaUsageItemDto("محصول کاتالوگ", pi.Product.Name, $"/products?id={pi.ProductId}"))
            .ToListAsync(cancellationToken);
        usages.AddRange(productImages);

        return new MediaUsageReportDto(usages.Count, usages);
    }

    private static string RegexReplaceInvalidFolderName(string folder)
    {
        var clean = System.Text.RegularExpressions.Regex.Replace(folder, @"[^a-zA-Z0-9_-]", "");
        return string.IsNullOrWhiteSpace(clean) ? "general" : clean;
    }
}

public record AdminMediaDto(
    Guid Id,
    string FileName,
    string StorageFileName,
    string FileUrl,
    string ContentType,
    long FileSize,
    int? Width,
    int? Height,
    string? AltText,
    string? Title,
    string Folder,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public record UpdateMediaMetadataRequestDto(
    string? Title,
    string? AltText);

public record MediaUsageReportDto(
    int TotalUsages,
    IReadOnlyList<MediaUsageItemDto> Usages);

public record MediaUsageItemDto(
    string Type,
    string Title,
    string Link);
