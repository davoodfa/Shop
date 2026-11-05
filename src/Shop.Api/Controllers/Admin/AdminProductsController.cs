using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Domain.Modules.Catalog;
using Shop.Domain.Modules.Identity;
using Shop.Infrastructure.Authentication;

namespace Shop.Api.Controllers.Admin;

[Authorize]
[Route("api/v1/admin/products")]
public class AdminProductsController : ApiController
{
    private readonly ICatalogService _catalogService;
    private readonly IValidator<CreateProductRequestDto> _createProductValidator;
    private readonly IValidator<UpdateProductRequestDto> _updateProductValidator;
    private readonly IValidator<CreateVariantRequestDto> _createVariantValidator;
    private readonly IValidator<UpdateVariantRequestDto> _updateVariantValidator;

    public AdminProductsController(
        ICatalogService catalogService,
        IValidator<CreateProductRequestDto> createProductValidator,
        IValidator<UpdateProductRequestDto> updateProductValidator,
        IValidator<CreateVariantRequestDto> createVariantValidator,
        IValidator<UpdateVariantRequestDto> updateVariantValidator)
    {
        _catalogService = catalogService;
        _createProductValidator = createProductValidator;
        _updateProductValidator = updateProductValidator;
        _createVariantValidator = createVariantValidator;
        _updateVariantValidator = updateVariantValidator;
    }

    [HttpGet]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<PagedList<ProductSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetProducts([FromQuery] AdminProductQueryFilter filter, CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetAdminProductsAsync(filter, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("{id:guid}")]
    [HasPermission(Permissions.Catalog.View)]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetProductById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetProductByIdAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> CreateProduct([FromBody] CreateProductRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createProductValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _catalogService.CreateProductAsync(request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> UpdateProduct(Guid id, [FromBody] UpdateProductRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateProductValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _catalogService.UpdateProductAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await _catalogService.DeleteProductAsync(id, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/publish")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> PublishProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await _catalogService.SetProductStatusAsync(id, ProductStatus.Published, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/unpublish")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> UnpublishProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await _catalogService.SetProductStatusAsync(id, ProductStatus.Draft, cancellationToken);
        return HandleResult(result);
    }

    [HttpPost("{id:guid}/archive")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> ArchiveProduct(Guid id, CancellationToken cancellationToken)
    {
        var result = await _catalogService.SetProductStatusAsync(id, ProductStatus.Archived, cancellationToken);
        return HandleResult(result);
    }

    #region Variants
    [HttpPost("{id:guid}/variants")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ProductVariantDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> AddVariant(Guid id, [FromBody] CreateVariantRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _createVariantValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _catalogService.AddVariantAsync(id, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/variants/{variantId:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<ProductVariantDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateVariant(Guid id, Guid variantId, [FromBody] UpdateVariantRequestDto request, CancellationToken cancellationToken)
    {
        var validation = await _updateVariantValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var firstError = validation.Errors[0];
            return HandleResult(Result.Failure(Error.Validation(firstError.PropertyName, firstError.ErrorMessage)));
        }

        var result = await _catalogService.UpdateVariantAsync(id, variantId, request, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}/variants/{variantId:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteVariant(Guid id, Guid variantId, CancellationToken cancellationToken)
    {
        var result = await _catalogService.DeleteVariantAsync(id, variantId, cancellationToken);
        return HandleResult(result);
    }
    #endregion

    #region Images
    [HttpPost("{id:guid}/images")]
    [HasPermission(Permissions.Catalog.Manage)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<ProductImageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> UploadImage(
        Guid id,
        IFormFile file,
        [FromForm] string? altText,
        [FromForm] bool isMain,
        [FromForm] int displayOrder,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return HandleResult(Result.Failure(Error.Validation("File", "Image file is required.")));
        }

        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
        {
            return HandleResult(Result.Failure(Error.Validation("File", $"Unsupported image format. Allowed: {string.Join(", ", allowedExtensions)}")));
        }

        using var stream = file.OpenReadStream();
        var result = await _catalogService.AddProductImageAsync(id, stream, file.FileName, file.ContentType, altText, isMain, displayOrder, cancellationToken);
        return HandleResult(result);
    }

    [HttpPut("{id:guid}/images/{imageId:guid}/main")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> SetMainImage(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _catalogService.SetMainImageAsync(id, imageId, cancellationToken);
        return HandleResult(result);
    }

    [HttpDelete("{id:guid}/images/{imageId:guid}")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken cancellationToken)
    {
        var result = await _catalogService.DeleteProductImageAsync(id, imageId, cancellationToken);
        return HandleResult(result);
    }
    #endregion

    #region Specifications
    [HttpPut("{id:guid}/specifications")]
    [HasPermission(Permissions.Catalog.Manage)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    public async Task<ActionResult> SyncSpecifications(Guid id, [FromBody] List<SpecificationItemDto> specifications, CancellationToken cancellationToken)
    {
        var result = await _catalogService.SyncProductSpecificationsAsync(id, specifications, cancellationToken);
        return HandleResult(result);
    }
    #endregion
}
