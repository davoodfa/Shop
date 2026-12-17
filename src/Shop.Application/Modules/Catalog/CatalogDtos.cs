using Shop.Domain.Modules.Catalog;

namespace Shop.Application.Modules.Catalog;

// Product DTOs
public record ProductSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    decimal BasePrice,
    decimal? CompareAtPrice,
    string? MainImageUrl,
    string? BrandName,
    string? PrimaryCategoryName,
    IReadOnlyList<string> Categories,
    ProductStatus Status,
    bool IsFeatured,
    bool IsAvailable,
    DateTime CreatedAtUtc,
    string? Sku = null,
    Guid? DefaultVariantId = null)
{
    public decimal Price => BasePrice;
}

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
    DateTime CreatedAtUtc)
{
    public decimal Price => BasePrice;
    public decimal? CompareAtPrice => Variants.FirstOrDefault(v => v.CompareAtPrice.HasValue)?.CompareAtPrice;
    public bool IsAvailable => Variants.Any(v => v.IsActive);
    public string? PrimaryCategoryName => Categories.FirstOrDefault(c => c.IsPrimary)?.CategoryName ?? Categories.FirstOrDefault()?.CategoryName;
}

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
    bool? InStock = null,
    bool? OnSale = null,
    string? SortBy = null, // "price_asc", "price_desc", "newest", "name", "popular"
    int PageNumber = 1,
    int PageSize = 20);

public record AdminProductQueryFilter(
    string? Search = null,
    Guid? CategoryId = null,
    Guid? BrandId = null,
    ProductStatus? Status = null,
    bool? InStock = null,
    string? SortBy = null,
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
    IReadOnlyList<VariantAttributeValueDto> Attributes)
{
    public bool IsAvailable => IsActive;
    public string Name => Attributes.Count > 0 ? string.Join(" / ", Attributes.Select(a => a.Value)) : Sku;
}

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
    int DisplayOrder)
{
    public string ImageUrl => Url;
}

// Specification DTOs
public record ProductSpecificationDto(
    Guid Id,
    Guid? AttributeId,
    Guid? AttributeValueId,
    string Group,
    string Name,
    string Value,
    int DisplayOrder)
{
    public string Key => Name;
    public string GroupName => Group;
}

public record SpecificationItemDto(
    Guid AttributeId,
    Guid AttributeValueId,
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
    int ProductsCount)
{
    public string? IconUrl => ImageUrl;
}

public record CategoryTreeDto(
    Guid Id,
    string Name,
    string Slug,
    string? ImageUrl,
    int DisplayOrder,
    IReadOnlyList<CategoryTreeDto> Children)
{
    public string? IconUrl => ImageUrl;
}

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

public record CategoryUploadedImageDto(string Url)
{
    public string ImageUrl => Url;
}

// Brand DTOs
public record BrandDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? LogoUrl,
    string? WebsiteUrl,
    bool IsActive,
    int ProductsCount)
{
    public string? ImageUrl => LogoUrl;
}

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
    string Group,
    AttributeUsageType UsageType,
    int DisplayOrder,
    IReadOnlyList<AttributeValueDto> Values);

public record AttributeValueDto(
    Guid Id,
    string Value,
    int DisplayOrder);

public record CreateAttributeRequestDto(
    string Name,
    string DisplayName,
    string? Group = null,
    AttributeUsageType UsageType = AttributeUsageType.Both,
    int DisplayOrder = 0,
    List<string>? InitialValues = null);

public record UpdateAttributeRequestDto(
    string Name,
    string DisplayName,
    string? Group = null,
    AttributeUsageType UsageType = AttributeUsageType.Both,
    int DisplayOrder = 0);

// Autocomplete DTOs
public record ProductSearchSuggestionDto(
    Guid Id,
    string Name,
    string Slug,
    decimal Price,
    decimal? CompareAtPrice,
    string? ImageUrl,
    string? CategoryName);

public record CategorySearchSuggestionDto(
    Guid Id,
    string Name,
    string Slug,
    string? ImageUrl);

public record BrandSearchSuggestionDto(
    Guid Id,
    string Name,
    string Slug,
    string? LogoUrl);

public record SearchAutocompleteResultDto(
    string Query,
    IReadOnlyList<ProductSearchSuggestionDto> Products,
    IReadOnlyList<CategorySearchSuggestionDto> Categories,
    IReadOnlyList<BrandSearchSuggestionDto> Brands);
