using Shop.Application.Common;
using Shop.Domain.Modules.Catalog;

namespace Shop.Application.Modules.Catalog;

public interface ICatalogService
{
    // Storefront queries
    Task<Result<PagedList<ProductSummaryDto>>> GetStorefrontProductsAsync(ProductQueryFilter filter, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> GetStorefrontProductBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<SearchAutocompleteResultDto>> SearchAutocompleteAsync(string query, int limit = 5, CancellationToken cancellationToken = default);

    // Admin product operations
    Task<Result<PagedList<ProductSummaryDto>>> GetAdminProductsAsync(AdminProductQueryFilter filter, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> CreateProductAsync(CreateProductRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ProductDetailDto>> UpdateProductAsync(Guid id, UpdateProductRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result> SetProductStatusAsync(Guid id, ProductStatus status, CancellationToken cancellationToken = default);

    // Variant operations
    Task<Result<ProductVariantDto>> AddVariantAsync(Guid productId, CreateVariantRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ProductVariantDto>> UpdateVariantAsync(Guid productId, Guid variantId, UpdateVariantRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteVariantAsync(Guid productId, Guid variantId, CancellationToken cancellationToken = default);

    // Images
    Task<Result<ProductImageDto>> AddProductImageAsync(Guid productId, Stream stream, string fileName, string contentType, string? altText = null, bool isMain = false, int displayOrder = 0, CancellationToken cancellationToken = default);
    Task<Result> SetMainImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken = default);
    Task<Result> DeleteProductImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken = default);

    // Specifications
    Task<Result> SyncProductSpecificationsAsync(Guid productId, List<SpecificationItemDto> specifications, CancellationToken cancellationToken = default);
}

public interface ICategoryService
{
    Task<Result<IReadOnlyList<CategoryDto>>> GetAllCategoriesAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<IReadOnlyList<CategoryTreeDto>>> GetCategoryTreeAsync(CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> CreateCategoryAsync(CreateCategoryRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> UpdateCategoryAsync(Guid id, UpdateCategoryRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<CategoryDto>> SetCategoryImageAsync(Guid id, string? imageUrl, CancellationToken cancellationToken = default);
    Task<Result> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBrandService
{
    Task<Result<IReadOnlyList<BrandDto>>> GetAllBrandsAsync(bool includeInactive = false, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> GetBrandByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> GetBrandBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> CreateBrandAsync(CreateBrandRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<BrandDto>> UpdateBrandAsync(Guid id, UpdateBrandRequestDto request, CancellationToken cancellationToken = default);
    Task<Result> DeleteBrandAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IAttributeService
{
    Task<Result<IReadOnlyList<ProductAttributeDto>>> GetAllAttributesAsync(CancellationToken cancellationToken = default);
    Task<Result<ProductAttributeDto>> GetAttributeByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Result<ProductAttributeDto>> CreateAttributeAsync(CreateAttributeRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<ProductAttributeDto>> UpdateAttributeAsync(Guid id, UpdateAttributeRequestDto request, CancellationToken cancellationToken = default);
    Task<Result<AttributeValueDto>> AddAttributeValueAsync(Guid attributeId, string value, int displayOrder = 0, CancellationToken cancellationToken = default);
    Task<Result> DeleteAttributeValueAsync(Guid attributeId, Guid valueId, CancellationToken cancellationToken = default);
    Task<Result> DeleteAttributeAsync(Guid id, CancellationToken cancellationToken = default);
}
