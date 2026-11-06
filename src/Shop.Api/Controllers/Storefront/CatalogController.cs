using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Api.Common;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;

namespace Shop.Api.Controllers.Storefront;

[AllowAnonymous]
[Route("api/v1/storefront/catalog")]
public class CatalogController : ApiController
{
    private readonly ICatalogService _catalogService;
    private readonly ICategoryService _categoryService;
    private readonly IBrandService _brandService;

    public CatalogController(
        ICatalogService catalogService,
        ICategoryService categoryService,
        IBrandService brandService)
    {
        _catalogService = catalogService;
        _categoryService = categoryService;
        _brandService = brandService;
    }

    [HttpGet("products")]
    [ProducesResponseType(typeof(ApiResponse<PagedList<ProductSummaryDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetProducts([FromQuery] ProductQueryFilter filter, CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetStorefrontProductsAsync(filter, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("products/{slug}")]
    [ProducesResponseType(typeof(ApiResponse<ProductDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> GetProductBySlug(string slug, CancellationToken cancellationToken)
    {
        var result = await _catalogService.GetStorefrontProductBySlugAsync(slug, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("categories")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<CategoryTreeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetCategoryTree(CancellationToken cancellationToken)
    {
        var result = await _categoryService.GetCategoryTreeAsync(cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("brands")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<BrandDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult> GetBrands(CancellationToken cancellationToken)
    {
        var result = await _brandService.GetAllBrandsAsync(includeInactive: false, cancellationToken);
        return HandleResult(result);
    }

    [HttpGet("search/autocomplete")]
    [ProducesResponseType(typeof(ApiResponse<SearchAutocompleteResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult> SearchAutocomplete([FromQuery] string? q, [FromQuery] int limit = 5, CancellationToken cancellationToken = default)
    {
        var result = await _catalogService.SearchAutocompleteAsync(q ?? string.Empty, limit, cancellationToken);
        return HandleResult(result);
    }
}
