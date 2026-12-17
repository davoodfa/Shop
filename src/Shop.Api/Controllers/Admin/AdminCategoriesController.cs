using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Domain.Modules.Cms;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;
using Shop.Infrastructure.Persistence;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/categories")]
public class AdminCategoriesController : ApiController
{
    private readonly ICategoryService _categoryService;
    private readonly IValidator<CreateCategoryRequestDto> _createValidator;
    private readonly IValidator<UpdateCategoryRequestDto> _updateValidator;
    private readonly ShopDbContext? _context;
    private readonly IWebHostEnvironment? _env;
    private readonly ILogger<AdminCategoriesController> _logger;

    public AdminCategoriesController(
        ICategoryService categoryService,
        IValidator<CreateCategoryRequestDto> createValidator,
        IValidator<UpdateCategoryRequestDto> updateValidator,
        ShopDbContext? context = null,
        IWebHostEnvironment? env = null,
        ILogger<AdminCategoriesController>? logger = null)
    {
        _categoryService = categoryService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _context = context;
        _env = env;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<AdminCategoriesController>.Instance;
    }

    [HttpGet]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetAll([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetAllCategoriesAsync(includeInactive, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("tree")]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryTreeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetTree(CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetCategoryTreeAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetCategoryByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Create([FromBody] CreateCategoryRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _categoryService.CreateCategoryAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpdateCategoryRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _categoryService.UpdateCategoryAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.DeleteCategoryAsync(id, cancellationToken);
        return HandleResult(result);
    }

    #region Category Image Endpoints

    [HttpPost("upload-image")]
    [HasPermission(Permissions.Catalog.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<CategoryUploadedImageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> UploadImage(IFormFile file, CancellationToken cancellationToken)
    {
        var saveResult = await SaveCategoryImageFileAsync(file, cancellationToken);
        if (!saveResult.IsSuccess)
        {
            return HandleResult(saveResult);
        }

        return HandleResult(Result.Success(new CategoryUploadedImageDto(saveResult.Value)));
    }

    [HttpPost("{id:guid}/image")]
    [HasPermission(Permissions.Catalog.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UploadCategoryImage(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        var saveResult = await SaveCategoryImageFileAsync(file, cancellationToken);
        if (!saveResult.IsSuccess)
        {
            return HandleResult(saveResult);
        }

        var updateResult = await _categoryService.SetCategoryImageAsync(id, saveResult.Value, cancellationToken);
        return HandleResult(updateResult);
    }

    [HttpDelete("{id:guid}/image")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteCategoryImage(Guid id, CancellationToken cancellationToken)
    {
        var result = await _categoryService.SetCategoryImageAsync(id, null, cancellationToken);
        return HandleResult(result);
    }

    private async Task<Result<string>> SaveCategoryImageFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return Result.Failure<string>(Error.Validation("File", "فایلی برای آپلود انتخاب نشده است."));
        }

        const long maxSizeBytes = 10 * 1024 * 1024;
        if (file.Length > maxSizeBytes)
        {
            return Result.Failure<string>(Error.Validation("File", "حجم تصویر دسته‌بندی بیش از حد مجاز است (حداکثر ۱۰ مگابایت)."));
        }

        var rawExt = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(rawExt) || !MediaSecurityHelper.IsAllowedExtension(rawExt))
        {
            return Result.Failure<string>(Error.Validation("File", "فرمت تصویر معتبر نیست. فرمت‌های مجاز: WebP, PNG, JPG, SVG"));
        }

        rawExt = rawExt.ToLowerInvariant();

        if (!string.IsNullOrWhiteSpace(file.ContentType) &&
            !file.ContentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase) &&
            !MediaSecurityHelper.IsMimeTypeConsistentWithExtension(file.ContentType, rawExt))
        {
            return Result.Failure<string>(Error.Validation("File", "محتوای فایل با نوع تصویر اعلام‌شده سازگار نیست."));
        }

        using var stream = file.OpenReadStream();
        var buffer = new byte[Math.Min(1024, file.Length)];
        await stream.ReadExactlyAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        stream.Position = 0;

        if (!MediaSecurityHelper.ValidateMagicBytes(buffer, rawExt))
        {
            return Result.Failure<string>(Error.Validation("File", "محتوای فایل با نوع تصویر اعلام‌شده سازگار نیست."));
        }

        var safeStorageName = MediaSecurityHelper.GetSafeStorageFileName(file.FileName);
        var relativeUrl = $"/uploads/categories/{safeStorageName}";

        var webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var targetDir = Path.Combine(webRoot, "uploads", "categories");

        try
        {
            Directory.CreateDirectory(targetDir);
            var physicalPath = Path.Combine(targetDir, safeStorageName);

            if (rawExt == ".svg")
            {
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

            // Sync to storefront directory if exists
            try
            {
                var storefrontDir = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "storefront", "public", "uploads", "categories"));
                if (Directory.Exists(Path.GetDirectoryName(storefrontDir)))
                {
                    Directory.CreateDirectory(storefrontDir);
                    var sfPath = Path.Combine(storefrontDir, safeStorageName);
                    System.IO.File.Copy(physicalPath, sfPath, true);
                }
            }
            catch (Exception syncEx)
            {
                _logger.LogWarning(syncEx, "Failed to sync category image to storefront directory.");
            }

            // Also register in MediaAssets if context is available
            if (_context != null)
            {
                try
                {
                    var contentType = file.ContentType;
                    if (string.IsNullOrWhiteSpace(contentType))
                    {
                        contentType = rawExt switch
                        {
                            ".jpg" or ".jpeg" => "image/jpeg",
                            ".png" => "image/png",
                            ".webp" => "image/webp",
                            ".svg" => "image/svg+xml",
                            _ => "image/jpeg"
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
                        altText: Path.GetFileNameWithoutExtension(file.FileName),
                        title: Path.GetFileNameWithoutExtension(file.FileName),
                        folder: "categories");

                    _context.MediaAssets.Add(mediaAsset);
                    await _context.SaveChangesAsync(cancellationToken);
                }
                catch (Exception mediaEx)
                {
                    _logger.LogWarning(mediaEx, "Failed to register category image in MediaAssets table.");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save category image '{FileName}'.", file.FileName);
            return Result.Failure<string>(Error.Failure("Storage.Error", "خطا در ذخیره‌سازی تصویر دسته‌بندی رخ داد."));
        }

        return Result.Success(relativeUrl);
    }

    #endregion
}
