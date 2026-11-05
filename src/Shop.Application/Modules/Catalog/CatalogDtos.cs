using Shop.Domain.Modules.Catalog;

namespace Shop.Application.Modules.Catalog;

// Product DTOs
public record ProductSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    decimal BasePrice,
    string? MainImageUrl,
    string? BrandName,
    IReadOnlyList<string> Categories,
    ProductStatus Status,
    bool IsFeatured,
    DateTime CreatedAtUtc);

public record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? ShortDescription,
    string? FullDescription,
    decimal BasePrice,
    ProductStatus Status,
    Guid? BrandId,
    string? BrandName,
    bool IsFeatured,
    string? MetaTitle,
    string? MetaDescription,
    string? MetaKeywords,
    IReadOnlyList<ProductCategoryDto> Categories,
    IReadOnlyList<ProductVariantDto> Variants,
    IReadOnlyList<ProductImageDto> Images,
    IReadOnlyList<ProductSpecificationDto> Specifications,
    DateTime CreatedAtUtc);

public record CreateProductRequestDto(
    string Name,
    string Slug,
    decimal BasePrice,
    string? ShortDescription = null,
    string? FullDescription = null,
    Guid? BrandId = null,
    bool IsFeatured = false,
    string? MetaTitle = null,
    string? MetaDescription = null,
    List<Guid>? CategoryIds = null,
    Guid? PrimaryCategoryId = null);

public record UpdateProductRequestDto(
    string Name,
    string Slug,
    decimal BasePrice,
    string? ShortDescription,
    string? FullDescription,
    Guid? BrandId,
    bool IsFeatured,
    string? MetaTitle,
    string? MetaDescription,
    string? MetaKeywords,
    List<Guid>? CategoryIds = null,
    Guid? PrimaryCategoryId = null);

public record ProductQueryFilter(
    string? Search = null,
    Guid? CategoryId = null,
    string? CategorySlug = null,
    Guid? BrandId = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool? IsFeatured = null,
    string? SortBy = null, // "price_asc", "price_desc", "newest", "name"
    int PageNumber = 1,
    int PageSize = 20);

public record AdminProductQueryFilter(
    string? Search = null,
    Guid? CategoryId = null,
    Guid? BrandId = null,
    ProductStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20);

// Variant DTOs
public record ProductVariantDto(
    Guid Id,
    string Sku,
    decimal Price,
    decimal? CompareAtPrice,
    decimal? CostPrice,
    double WeightKg,
    bool IsActive,
    IReadOnlyList<VariantAttributeValueDto> Attributes);

public record VariantAttributeValueDto(
    Guid AttributeId,
    string AttributeName,
    Guid AttributeValueId,
    string Value);

public record CreateVariantRequestDto(
    string Sku,
    decimal Price,
    decimal? CompareAtPrice = null,
    decimal? CostPrice = null,
    double WeightKg = 0,
    List<Guid>? AttributeValueIds = null);

public record UpdateVariantRequestDto(
    string Sku,
    decimal Price,
    decimal? CompareAtPrice,
    decimal? CostPrice,
    double WeightKg,
    bool IsActive,
    List<Guid>? AttributeValueIds = null);

// Image DTOs
public record ProductImageDto(
    Guid Id,
    string Url,
    string? AltText,
    bool IsMain,
    int DisplayOrder);

// Specification DTOs
public record ProductSpecificationDto(
    Guid Id,
    string Group,
    string Name,
    string Value,
    int DisplayOrder);

public record SpecificationItemDto(
    string Group,
    string Name,
    string Value,
    int DisplayOrder = 0);

// Category DTOs
public record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive,
    int ProductsCount);

public record CategoryTreeDto(
    Guid Id,
    string Name,
    string Slug,
    string? ImageUrl,
    int DisplayOrder,
    IReadOnlyList<CategoryTreeDto> Children);

public record CreateCategoryRequestDto(
    string Name,
    string Slug,
    string? Description = null,
    string? ImageUrl = null,
    Guid? ParentCategoryId = null,
    int DisplayOrder = 0);

public record UpdateCategoryRequestDto(
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive);

public record ProductCategoryDto(
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    bool IsPrimary);

// Brand DTOs
public record BrandDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? LogoUrl,
    string? WebsiteUrl,
    bool IsActive,
    int ProductsCount);

public record CreateBrandRequestDto(
    string Name,
    string Slug,
    string? Description = null,
    string? LogoUrl = null,
    string? WebsiteUrl = null);

public record UpdateBrandRequestDto(
    string Name,
    string Slug,
    string? Description,
    string? LogoUrl,
    string? WebsiteUrl,
    bool IsActive);

// Attribute DTOs
public record ProductAttributeDto(
    Guid Id,
    string Name,
    string DisplayName,
    IReadOnlyList<AttributeValueDto> Values);

public record AttributeValueDto(
    Guid Id,
    string Value,
    int DisplayOrder);

public record CreateAttributeRequestDto(
    string Name,
    string DisplayName,
    List<string>? InitialValues = null);
