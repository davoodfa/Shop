using Microsoft.EntityFrameworkCore;
using Shop.Application.Common;
using Shop.Application.Modules.Catalog;
using Shop.Domain.Modules.Catalog;
using Shop.Infrastructure.Persistence;

namespace Shop.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly ShopDbContext _context;

    public CategoryService(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<CategoryDto>>> GetAllCategoriesAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Categories.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(c => c.IsActive);
        }

        var categories = await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.ImageUrl,
                c.ParentCategoryId,
                c.DisplayOrder,
                c.IsActive,
                c.ProductCategories.Count(pc => !pc.Product.IsDeleted)))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<CategoryDto>>(categories);
    }

    public async Task<Result<IReadOnlyList<CategoryTreeDto>>> GetCategoryTreeAsync(CancellationToken cancellationToken = default)
    {
        var allActive = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        var tree = BuildTree(allActive, null);
        return Result.Success<IReadOnlyList<CategoryTreeDto>>(tree);
    }

    private static List<CategoryTreeDto> BuildTree(List<Category> allCategories, Guid? parentId)
    {
        return allCategories
            .Where(c => c.ParentCategoryId == parentId)
            .Select(c => new CategoryTreeDto(
                c.Id,
                c.Name,
                c.Slug,
                c.ImageUrl,
                c.DisplayOrder,
                BuildTree(allCategories, c.Id)))
            .ToList();
    }

    public async Task<Result<CategoryDto>> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.ImageUrl,
                c.ParentCategoryId,
                c.DisplayOrder,
                c.IsActive,
                c.ProductCategories.Count(pc => !pc.Product.IsDeleted)))
            .FirstOrDefaultAsync(cancellationToken);

        if (category is null)
        {
            return Error.NotFound("Category.NotFound", $"Category with id '{id}' was not found.");
        }

        return Result<CategoryDto>.Success(category);
    }

    public async Task<Result<CategoryDto>> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var category = await _context.Categories
            .AsNoTracking()
            .Where(c => c.Slug == normalizedSlug)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.ImageUrl,
                c.ParentCategoryId,
                c.DisplayOrder,
                c.IsActive,
                c.ProductCategories.Count(pc => !pc.Product.IsDeleted)))
            .FirstOrDefaultAsync(cancellationToken);

        if (category is null)
        {
            return Error.NotFound("Category.NotFound", $"Category with slug '{slug}' was not found.");
        }

        return Result<CategoryDto>.Success(category);
    }

    public async Task<Result<CategoryDto>> CreateCategoryAsync(CreateCategoryRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var exists = await _context.Categories.AnyAsync(c => c.Slug == normalizedSlug, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Category.DuplicateSlug", $"Category slug '{normalizedSlug}' is already in use.");
        }

        if (request.ParentCategoryId.HasValue)
        {
            var parentExists = await _context.Categories.AnyAsync(c => c.Id == request.ParentCategoryId.Value, cancellationToken);
            if (!parentExists)
            {
                return Error.NotFound("Category.ParentNotFound", $"Parent category with id '{request.ParentCategoryId.Value}' was not found.");
            }
        }

        var category = Category.Create(
            request.Name,
            request.Slug,
            request.Description,
            request.ImageUrl,
            request.ParentCategoryId,
            request.DisplayOrder);

        _context.Categories.Add(category);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCategoryByIdAsync(category.Id, cancellationToken);
    }

    public async Task<Result<CategoryDto>> UpdateCategoryAsync(Guid id, UpdateCategoryRequestDto request, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound("Category.NotFound", $"Category with id '{id}' was not found.");
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var slugExists = await _context.Categories.AnyAsync(c => c.Slug == normalizedSlug && c.Id != id, cancellationToken);
        if (slugExists)
        {
            return Error.Conflict("Category.DuplicateSlug", $"Category slug '{normalizedSlug}' is already in use.");
        }

        if (request.ParentCategoryId.HasValue)
        {
            if (request.ParentCategoryId.Value == id)
            {
                return Error.Validation("Category.SelfParent", "A category cannot be its own parent.");
            }

            var parentExists = await _context.Categories.AnyAsync(c => c.Id == request.ParentCategoryId.Value, cancellationToken);
            if (!parentExists)
            {
                return Error.NotFound("Category.ParentNotFound", $"Parent category with id '{request.ParentCategoryId.Value}' was not found.");
            }
        }

        category.Update(
            request.Name,
            request.Slug,
            request.Description,
            request.ImageUrl,
            request.ParentCategoryId,
            request.DisplayOrder);

        category.SetActive(request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetCategoryByIdAsync(category.Id, cancellationToken);
    }

    public async Task<Result<CategoryDto>> SetCategoryImageAsync(Guid id, string? imageUrl, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound("Category.NotFound", $"Category with id '{id}' was not found.");
        }

        category.SetImageUrl(imageUrl);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetCategoryByIdAsync(id, cancellationToken);
    }

    public async Task<Result> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _context.Categories
            .Include(c => c.SubCategories)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            return Error.NotFound("Category.NotFound", $"Category with id '{id}' was not found.");
        }

        if (category.SubCategories.Any(sc => !sc.IsDeleted))
        {
            return Error.Validation("Category.HasSubcategories", "Cannot delete category that contains subcategories.");
        }

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public class BrandService : IBrandService
{
    private readonly ShopDbContext _context;

    public BrandService(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<BrandDto>>> GetAllBrandsAsync(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var query = _context.Brands.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(b => b.IsActive);
        }

        var brands = await query
            .OrderBy(b => b.Name)
            .Select(b => new BrandDto(
                b.Id,
                b.Name,
                b.Slug,
                b.Description,
                b.LogoUrl,
                b.WebsiteUrl,
                b.IsActive,
                _context.Products.Count(p => p.BrandId == b.Id && !p.IsDeleted)))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<BrandDto>>(brands);
    }

    public async Task<Result<BrandDto>> GetBrandByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var brand = await _context.Brands
            .AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new BrandDto(
                b.Id,
                b.Name,
                b.Slug,
                b.Description,
                b.LogoUrl,
                b.WebsiteUrl,
                b.IsActive,
                _context.Products.Count(p => p.BrandId == b.Id && !p.IsDeleted)))
            .FirstOrDefaultAsync(cancellationToken);

        if (brand is null)
        {
            return Error.NotFound("Brand.NotFound", $"Brand with id '{id}' was not found.");
        }

        return Result<BrandDto>.Success(brand);
    }

    public async Task<Result<BrandDto>> GetBrandBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var brand = await _context.Brands
            .AsNoTracking()
            .Where(b => b.Slug == normalizedSlug)
            .Select(b => new BrandDto(
                b.Id,
                b.Name,
                b.Slug,
                b.Description,
                b.LogoUrl,
                b.WebsiteUrl,
                b.IsActive,
                _context.Products.Count(p => p.BrandId == b.Id && !p.IsDeleted)))
            .FirstOrDefaultAsync(cancellationToken);

        if (brand is null)
        {
            return Error.NotFound("Brand.NotFound", $"Brand with slug '{slug}' was not found.");
        }

        return Result<BrandDto>.Success(brand);
    }

    public async Task<Result<BrandDto>> CreateBrandAsync(CreateBrandRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var exists = await _context.Brands.AnyAsync(b => b.Slug == normalizedSlug, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Brand.DuplicateSlug", $"Brand slug '{normalizedSlug}' is already in use.");
        }

        var brand = Brand.Create(
            request.Name,
            request.Slug,
            request.Description,
            request.LogoUrl,
            request.WebsiteUrl);

        _context.Brands.Add(brand);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetBrandByIdAsync(brand.Id, cancellationToken);
    }

    public async Task<Result<BrandDto>> UpdateBrandAsync(Guid id, UpdateBrandRequestDto request, CancellationToken cancellationToken = default)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (brand is null)
        {
            return Error.NotFound("Brand.NotFound", $"Brand with id '{id}' was not found.");
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var slugExists = await _context.Brands.AnyAsync(b => b.Slug == normalizedSlug && b.Id != id, cancellationToken);
        if (slugExists)
        {
            return Error.Conflict("Brand.DuplicateSlug", $"Brand slug '{normalizedSlug}' is already in use.");
        }

        brand.Update(
            request.Name,
            request.Slug,
            request.Description,
            request.LogoUrl,
            request.WebsiteUrl);

        brand.SetActive(request.IsActive);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetBrandByIdAsync(brand.Id, cancellationToken);
    }

    public async Task<Result> DeleteBrandAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var brand = await _context.Brands.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (brand is null)
        {
            return Error.NotFound("Brand.NotFound", $"Brand with id '{id}' was not found.");
        }

        _context.Brands.Remove(brand);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public class AttributeService : IAttributeService
{
    private readonly ShopDbContext _context;

    public AttributeService(ShopDbContext context)
    {
        _context = context;
    }

    public async Task<Result<IReadOnlyList<ProductAttributeDto>>> GetAllAttributesAsync(CancellationToken cancellationToken = default)
    {
        var attributes = await _context.ProductAttributes
            .AsNoTracking()
            .Include(pa => pa.Values)
            .OrderBy(pa => pa.DisplayOrder)
            .ThenBy(pa => pa.DisplayName)
            .Select(pa => new ProductAttributeDto(
                pa.Id,
                pa.Name,
                pa.DisplayName,
                pa.Group,
                pa.UsageType,
                pa.DisplayOrder,
                pa.Values.OrderBy(v => v.DisplayOrder).Select(v => new AttributeValueDto(v.Id, v.Value, v.DisplayOrder)).ToList()))
            .ToListAsync(cancellationToken);

        return Result.Success<IReadOnlyList<ProductAttributeDto>>(attributes);
    }

    public async Task<Result<ProductAttributeDto>> GetAttributeByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var attribute = await _context.ProductAttributes
            .AsNoTracking()
            .Include(pa => pa.Values)
            .Where(pa => pa.Id == id)
            .Select(pa => new ProductAttributeDto(
                pa.Id,
                pa.Name,
                pa.DisplayName,
                pa.Group,
                pa.UsageType,
                pa.DisplayOrder,
                pa.Values.OrderBy(v => v.DisplayOrder).Select(v => new AttributeValueDto(v.Id, v.Value, v.DisplayOrder)).ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (attribute is null)
        {
            return Error.NotFound("Attribute.NotFound", $"Attribute with id '{id}' was not found.");
        }

        return Result<ProductAttributeDto>.Success(attribute);
    }

    public async Task<Result<ProductAttributeDto>> CreateAttributeAsync(CreateAttributeRequestDto request, CancellationToken cancellationToken = default)
    {
        var exists = await _context.ProductAttributes.AnyAsync(pa => pa.Name.ToLower() == request.Name.Trim().ToLower(), cancellationToken);
        if (exists)
        {
            return Error.Conflict("Attribute.DuplicateName", $"Attribute name '{request.Name}' already exists.");
        }

        var attribute = ProductAttribute.Create(
            request.Name,
            request.DisplayName,
            request.Group,
            request.UsageType,
            request.DisplayOrder);

        if (request.InitialValues is not null)
        {
            var order = 0;
            foreach (var val in request.InitialValues)
            {
                attribute.AddValue(val, order++);
            }
        }

        _context.ProductAttributes.Add(attribute);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetAttributeByIdAsync(attribute.Id, cancellationToken);
    }

    public async Task<Result<ProductAttributeDto>> UpdateAttributeAsync(Guid id, UpdateAttributeRequestDto request, CancellationToken cancellationToken = default)
    {
        var attribute = await _context.ProductAttributes.FirstOrDefaultAsync(pa => pa.Id == id, cancellationToken);
        if (attribute is null)
        {
            return Error.NotFound("Attribute.NotFound", $"Attribute with id '{id}' was not found.");
        }

        var normalizedName = request.Name.Trim().ToLower();
        var duplicate = await _context.ProductAttributes.AnyAsync(pa => pa.Id != id && pa.Name.ToLower() == normalizedName, cancellationToken);
        if (duplicate)
        {
            return Error.Conflict("Attribute.DuplicateName", $"Attribute name '{request.Name}' already exists.");
        }

        attribute.Update(
            request.Name,
            request.DisplayName,
            request.Group,
            request.UsageType,
            request.DisplayOrder);

        await _context.SaveChangesAsync(cancellationToken);
        return await GetAttributeByIdAsync(attribute.Id, cancellationToken);
    }

    public async Task<Result<AttributeValueDto>> AddAttributeValueAsync(Guid attributeId, string value, int displayOrder = 0, CancellationToken cancellationToken = default)
    {
        var attribute = await _context.ProductAttributes
            .Include(pa => pa.Values)
            .FirstOrDefaultAsync(pa => pa.Id == attributeId, cancellationToken);

        if (attribute is null)
        {
            return Error.NotFound("Attribute.NotFound", $"Attribute with id '{attributeId}' was not found.");
        }

        var attrValue = attribute.AddValue(value, displayOrder);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<AttributeValueDto>.Success(new AttributeValueDto(attrValue.Id, attrValue.Value, attrValue.DisplayOrder));
    }

    public async Task<Result> DeleteAttributeValueAsync(Guid attributeId, Guid valueId, CancellationToken cancellationToken = default)
    {
        var attribute = await _context.ProductAttributes
            .Include(pa => pa.Values)
            .FirstOrDefaultAsync(pa => pa.Id == attributeId, cancellationToken);

        if (attribute is null)
        {
            return Error.NotFound("Attribute.NotFound", $"Attribute with id '{attributeId}' was not found.");
        }

        attribute.RemoveValue(valueId);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteAttributeAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var attribute = await _context.ProductAttributes.FirstOrDefaultAsync(pa => pa.Id == id, cancellationToken);
        if (attribute is null)
        {
            return Error.NotFound("Attribute.NotFound", $"Attribute with id '{id}' was not found.");
        }

        _context.ProductAttributes.Remove(attribute);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public class CatalogService : ICatalogService
{
    private readonly ShopDbContext _context;
    private readonly IFileStorageService _fileStorageService;

    public CatalogService(ShopDbContext context, IFileStorageService fileStorageService)
    {
        _context = context;
        _fileStorageService = fileStorageService;
    }

    public async Task<Result<PagedList<ProductSummaryDto>>> GetStorefrontProductsAsync(ProductQueryFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Products
            .AsNoTracking()
            .Where(p => p.Status == ProductStatus.Published);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var variants = PersianTextNormalizer.GetSearchVariants(filter.Search);
            if (variants.Count > 0)
            {
                var v1 = variants[0];
                var v2 = variants.Count > 1 ? variants[1] : null;
                var v3 = variants.Count > 2 ? variants[2] : null;

                query = query.Where(p =>
                    p.Name.Contains(v1) ||
                    (p.ShortDescription != null && p.ShortDescription.Contains(v1)) ||
                    (v2 != null && (p.Name.Contains(v2) || (p.ShortDescription != null && p.ShortDescription.Contains(v2)))) ||
                    (v3 != null && (p.Name.Contains(v3) || (p.ShortDescription != null && p.ShortDescription.Contains(v3)))));
            }
        }

        if (filter.CategoryId.HasValue)
        {
            var categoryIds = await GetCategoryWithDescendantsIdsAsync(filter.CategoryId.Value, cancellationToken);
            query = query.Where(p => p.ProductCategories.Any(pc => categoryIds.Contains(pc.CategoryId)));
        }
        else if (!string.IsNullOrWhiteSpace(filter.CategorySlug))
        {
            var normalizedSlug = filter.CategorySlug.Trim().ToLowerInvariant();
            var category = await _context.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == normalizedSlug, cancellationToken);
            if (category is not null)
            {
                var categoryIds = await GetCategoryWithDescendantsIdsAsync(category.Id, cancellationToken);
                query = query.Where(p => p.ProductCategories.Any(pc => categoryIds.Contains(pc.CategoryId)));
            }
            else
            {
                return Result<PagedList<ProductSummaryDto>>.Success(PagedList<ProductSummaryDto>.Empty(filter.PageNumber, filter.PageSize));
            }
        }

        if (filter.BrandId.HasValue)
        {
            query = query.Where(p => p.BrandId == filter.BrandId.Value);
        }

        if (filter.MinPrice.HasValue)
        {
            query = query.Where(p => p.BasePrice >= filter.MinPrice.Value);
        }

        if (filter.MaxPrice.HasValue)
        {
            query = query.Where(p => p.BasePrice <= filter.MaxPrice.Value);
        }

        if (filter.IsFeatured.HasValue)
        {
            query = query.Where(p => p.IsFeatured == filter.IsFeatured.Value);
        }

        if (filter.InStock == true)
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive));
        }

        if (filter.OnSale == true)
        {
            query = query.Where(p => p.Variants.Any(v => v.CompareAtPrice != null && v.CompareAtPrice > v.Price));
        }

        // Sorting
        query = filter.SortBy?.ToLowerInvariant() switch
        {
            "price_asc" => query.OrderBy(p => p.BasePrice),
            "price_desc" => query.OrderByDescending(p => p.BasePrice),
            "name" => query.OrderBy(p => p.Name),
            "newest" => query.OrderByDescending(p => p.CreatedAtUtc),
            "popular" => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAtUtc),
            _ => query.OrderByDescending(p => p.CreatedAtUtc)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductSummaryDto(
                p.Id,
                p.Name,
                p.Slug,
                p.BasePrice,
                p.Variants.OrderBy(v => v.Price).Select(v => v.CompareAtPrice).FirstOrDefault(),
                p.Images.OrderBy(i => !i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => i.Url).FirstOrDefault(),
                p.Brand != null ? p.Brand.Name : null,
                p.ProductCategories.OrderBy(pc => !pc.IsPrimary).Select(pc => pc.Category.Name).FirstOrDefault(),
                p.ProductCategories.Select(pc => pc.Category.Name).ToList(),
                p.Status,
                p.IsFeatured,
                p.Variants.Any(v => v.IsActive),
                p.CreatedAtUtc,
                p.Variants.OrderByDescending(v => v.IsActive).ThenBy(v => v.Price).Select(v => v.Sku).FirstOrDefault(),
                p.Variants.OrderByDescending(v => v.IsActive).ThenBy(v => v.Price).Select(v => (Guid?)v.Id).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return Result<PagedList<ProductSummaryDto>>.Success(new PagedList<ProductSummaryDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<SearchAutocompleteResultDto>> SearchAutocompleteAsync(string query, int limit = 5, CancellationToken cancellationToken = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, 20);
        var variants = PersianTextNormalizer.GetSearchVariants(query);

        if (variants.Count == 0)
        {
            return Result<SearchAutocompleteResultDto>.Success(new SearchAutocompleteResultDto(
                query ?? string.Empty,
                Array.Empty<ProductSearchSuggestionDto>(),
                Array.Empty<CategorySearchSuggestionDto>(),
                Array.Empty<BrandSearchSuggestionDto>()));
        }

        var v1 = variants[0];
        var v2 = variants.Count > 1 ? variants[1] : null;
        var v3 = variants.Count > 2 ? variants[2] : null;

        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.Status == ProductStatus.Published &&
                (p.Name.Contains(v1) ||
                 (p.ShortDescription != null && p.ShortDescription.Contains(v1)) ||
                 (v2 != null && (p.Name.Contains(v2) || (p.ShortDescription != null && p.ShortDescription.Contains(v2)))) ||
                 (v3 != null && (p.Name.Contains(v3) || (p.ShortDescription != null && p.ShortDescription.Contains(v3))))))
            .OrderByDescending(p => p.IsFeatured)
            .ThenByDescending(p => p.CreatedAtUtc)
            .Take(clampedLimit)
            .Select(p => new ProductSearchSuggestionDto(
                p.Id,
                p.Name,
                p.Slug,
                p.BasePrice,
                p.Variants.OrderBy(v => v.Price).Select(v => v.CompareAtPrice).FirstOrDefault(),
                p.Images.OrderBy(i => !i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => i.Url).FirstOrDefault(),
                p.ProductCategories.OrderBy(pc => !pc.IsPrimary).Select(pc => pc.Category.Name).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        var categories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.IsActive &&
                (c.Name.Contains(v1) ||
                 (v2 != null && c.Name.Contains(v2)) ||
                 (v3 != null && c.Name.Contains(v3))))
            .OrderBy(c => c.DisplayOrder)
            .Take(clampedLimit)
            .Select(c => new CategorySearchSuggestionDto(c.Id, c.Name, c.Slug, c.ImageUrl))
            .ToListAsync(cancellationToken);

        var brands = await _context.Brands
            .AsNoTracking()
            .Where(b => b.IsActive &&
                (b.Name.Contains(v1) ||
                 (v2 != null && b.Name.Contains(v2)) ||
                 (v3 != null && b.Name.Contains(v3))))
            .OrderBy(b => b.Name)
            .Take(clampedLimit)
            .Select(b => new BrandSearchSuggestionDto(b.Id, b.Name, b.Slug, b.LogoUrl))
            .ToListAsync(cancellationToken);

        return Result<SearchAutocompleteResultDto>.Success(new SearchAutocompleteResultDto(
            query,
            products,
            categories,
            brands));
    }

    public async Task<Result<ProductDetailDto>> GetStorefrontProductBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.ProductCategories).ThenInclude(pc => pc.Category)
            .Include(p => p.Images)
            .Include(p => p.Variants).ThenInclude(v => v.VariantAttributes).ThenInclude(va => va.AttributeValue).ThenInclude(av => av.Attribute)
            .Include(p => p.Specifications)
            .FirstOrDefaultAsync(p => p.Slug == normalizedSlug && p.Status == ProductStatus.Published, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with slug '{slug}' was not found.");
        }

        return Result<ProductDetailDto>.Success(MapToDetailDto(product));
    }

    public async Task<Result<PagedList<ProductSummaryDto>>> GetAdminProductsAsync(AdminProductQueryFilter filter, CancellationToken cancellationToken = default)
    {
        var query = _context.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var variants = PersianTextNormalizer.GetSearchVariants(filter.Search);
            if (variants.Count > 0)
            {
                var v1 = variants[0];
                var v2 = variants.Count > 1 ? variants[1] : null;
                var v3 = variants.Count > 2 ? variants[2] : null;

                var trimmed = filter.Search.Trim();
                query = query.Where(p =>
                    p.Name.Contains(v1) ||
                    p.Slug.Contains(v1) ||
                    p.Variants.Any(v => v.Sku.Contains(trimmed)) ||
                    (v2 != null && (p.Name.Contains(v2) || p.Slug.Contains(v2))) ||
                    (v3 != null && (p.Name.Contains(v3) || p.Slug.Contains(v3))));
            }
            else
            {
                var trimmed = filter.Search.Trim();
                query = query.Where(p => p.Variants.Any(v => v.Sku.Contains(trimmed)));
            }
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(p => p.ProductCategories.Any(pc => pc.CategoryId == filter.CategoryId.Value));
        }

        if (filter.BrandId.HasValue)
        {
            query = query.Where(p => p.BrandId == filter.BrandId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(p => p.Status == filter.Status.Value);
        }

        if (filter.InStock.HasValue)
        {
            query = filter.InStock.Value
                ? query.Where(p => p.Variants.Any(v => v.IsActive))
                : query.Where(p => !p.Variants.Any(v => v.IsActive));
        }

        if (!string.IsNullOrWhiteSpace(filter.SortBy))
        {
            query = filter.SortBy switch
            {
                "price_asc" => query.OrderBy(p => p.BasePrice),
                "price_desc" => query.OrderByDescending(p => p.BasePrice),
                "name" => query.OrderBy(p => p.Name),
                "oldest" => query.OrderBy(p => p.CreatedAtUtc),
                _ => query.OrderByDescending(p => p.CreatedAtUtc)
            };
        }
        else
        {
            query = query.OrderByDescending(p => p.CreatedAtUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductSummaryDto(
                p.Id,
                p.Name,
                p.Slug,
                p.BasePrice,
                p.Variants.OrderBy(v => v.Price).Select(v => v.CompareAtPrice).FirstOrDefault(),
                p.Images.OrderBy(i => !i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => i.Url).FirstOrDefault(),
                p.Brand != null ? p.Brand.Name : null,
                p.ProductCategories.OrderBy(pc => !pc.IsPrimary).Select(pc => pc.Category.Name).FirstOrDefault(),
                p.ProductCategories.Select(pc => pc.Category.Name).ToList(),
                p.Status,
                p.IsFeatured,
                p.Variants.Any(v => v.IsActive),
                p.CreatedAtUtc,
                p.Variants.OrderBy(v => v.Price).Select(v => v.Sku).FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return Result<PagedList<ProductSummaryDto>>.Success(new PagedList<ProductSummaryDto>(items, totalCount, pageNumber, pageSize));
    }

    public async Task<Result<ProductDetailDto>> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .AsNoTracking()
            .Include(p => p.Brand)
            .Include(p => p.ProductCategories).ThenInclude(pc => pc.Category)
            .Include(p => p.Images)
            .Include(p => p.Variants).ThenInclude(v => v.VariantAttributes).ThenInclude(va => va.AttributeValue).ThenInclude(av => av.Attribute)
            .Include(p => p.Specifications)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{id}' was not found.");
        }

        return Result<ProductDetailDto>.Success(MapToDetailDto(product));
    }

    public async Task<Result<ProductDetailDto>> CreateProductAsync(CreateProductRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var exists = await _context.Products.AnyAsync(p => p.Slug == normalizedSlug, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Product.DuplicateSlug", $"Product slug '{normalizedSlug}' is already in use.");
        }

        if (request.BrandId.HasValue)
        {
            var brandExists = await _context.Brands.AnyAsync(b => b.Id == request.BrandId.Value, cancellationToken);
            if (!brandExists)
            {
                return Error.NotFound("Brand.NotFound", $"Brand with id '{request.BrandId.Value}' was not found.");
            }
        }

        var product = Product.Create(
            request.Name,
            request.Slug,
            request.BasePrice,
            request.ShortDescription,
            request.FullDescription,
            request.BrandId,
            request.IsFeatured,
            request.MetaTitle,
            request.MetaDescription);

        if (request.CategoryIds is not null && request.CategoryIds.Count > 0)
        {
            foreach (var catId in request.CategoryIds.Distinct())
            {
                var isPrimary = request.PrimaryCategoryId.HasValue && request.PrimaryCategoryId.Value == catId;
                product.AddCategory(catId, isPrimary);
            }
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync(cancellationToken);

        return await GetProductByIdAsync(product.Id, cancellationToken);
    }

    public async Task<Result<ProductDetailDto>> UpdateProductAsync(Guid id, UpdateProductRequestDto request, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.ProductCategories)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{id}' was not found.");
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var exists = await _context.Products.AnyAsync(p => p.Slug == normalizedSlug && p.Id != id, cancellationToken);
        if (exists)
        {
            return Error.Conflict("Product.DuplicateSlug", $"Product slug '{normalizedSlug}' is already in use.");
        }

        if (request.BrandId.HasValue)
        {
            var brandExists = await _context.Brands.AnyAsync(b => b.Id == request.BrandId.Value, cancellationToken);
            if (!brandExists)
            {
                return Error.NotFound("Brand.NotFound", $"Brand with id '{request.BrandId.Value}' was not found.");
            }
        }

        product.UpdateDetails(
            request.Name,
            request.Slug,
            request.BasePrice,
            request.ShortDescription,
            request.FullDescription,
            request.BrandId,
            request.IsFeatured,
            request.MetaTitle,
            request.MetaDescription,
            request.MetaKeywords);

        if (request.CategoryIds is not null)
        {
            var distinctCategoryIds = request.CategoryIds.Distinct().ToList();

            var softDeletedCategories = await _context.ProductCategories
                .IgnoreQueryFilters()
                .Where(pc => pc.ProductId == id && pc.IsDeleted && distinctCategoryIds.Contains(pc.CategoryId))
                .ToListAsync(cancellationToken);

            foreach (var pc in softDeletedCategories)
            {
                pc.IsDeleted = false;
                pc.DeletedAtUtc = null;
                pc.DeletedBy = null;
            }

            var categoryTuples = distinctCategoryIds.Select(cid => (cid, request.PrimaryCategoryId == cid));
            product.SyncCategories(categoryTuples);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return await GetProductByIdAsync(product.Id, cancellationToken);
    }

    public async Task<Result> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{id}' was not found.");
        }

        var variantIds = product.Variants.Select(v => v.Id).ToList();
        if (variantIds.Count > 0)
        {
            var staleCartItems = await _context.CartItems
                .Where(ci => variantIds.Contains(ci.ProductVariantId))
                .ToListAsync(cancellationToken);
            if (staleCartItems.Count > 0)
            {
                _context.CartItems.RemoveRange(staleCartItems);
            }

            foreach (var variant in product.Variants)
            {
                _context.ProductVariants.Remove(variant);
            }
        }

        _context.Products.Remove(product);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> SetProductStatusAsync(Guid id, ProductStatus status, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{id}' was not found.");
        }

        product.SetStatus(status);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<ProductVariantDto>> AddVariantAsync(Guid productId, CreateVariantRequestDto request, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Variants).ThenInclude(v => v.VariantAttributes)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        var skuExists = await _context.ProductVariants.AnyAsync(v => v.Sku == normalizedSku, cancellationToken);
        if (skuExists)
        {
            return Error.Conflict("Variant.DuplicateSku", $"SKU '{normalizedSku}' is already registered.");
        }

        var variant = product.AddVariant(
            request.Sku,
            request.Price,
            request.CompareAtPrice,
            request.CostPrice,
            request.WeightKg);

        if (request.AttributeValueIds is not null && request.AttributeValueIds.Count > 0)
        {
            var validationError = await ValidateVariantAttributeValuesAsync(request.AttributeValueIds, cancellationToken);
            if (validationError is not null)
            {
                return validationError;
            }

            foreach (var attrValId in request.AttributeValueIds.Distinct())
            {
                variant.AddAttributeValue(attrValId);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        // Automatically link initial stock item in default warehouse if present
        var defaultWh = await _context.Warehouses.FirstOrDefaultAsync(w => w.IsDefault && w.IsActive && !w.IsDeleted, cancellationToken)
            ?? await _context.Warehouses.FirstOrDefaultAsync(w => w.IsActive && !w.IsDeleted, cancellationToken);
        if (defaultWh is not null)
        {
            var hasStock = await _context.StockItems.AnyAsync(s => s.ProductVariantId == variant.Id && s.WarehouseId == defaultWh.Id, cancellationToken);
            if (!hasStock)
            {
                var stockItem = Domain.Modules.Inventory.StockItem.Create(
                    productVariantId: variant.Id,
                    warehouseId: defaultWh.Id,
                    sku: variant.Sku,
                    initialQuantityOnHand: 0,
                    reorderPoint: 0);
                _context.StockItems.Add(stockItem);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        // Fetch saved variant with nav properties
        var savedVariant = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.VariantAttributes).ThenInclude(va => va.AttributeValue).ThenInclude(av => av.Attribute)
            .FirstAsync(v => v.Id == variant.Id, cancellationToken);

        return Result<ProductVariantDto>.Success(MapToVariantDto(savedVariant));
    }

    public async Task<Result<ProductVariantDto>> UpdateVariantAsync(Guid productId, Guid variantId, UpdateVariantRequestDto request, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Variants).ThenInclude(v => v.VariantAttributes)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        var variant = product.Variants.FirstOrDefault(v => v.Id == variantId);
        if (variant is null)
        {
            return Error.NotFound("Variant.NotFound", $"Variant with id '{variantId}' was not found on this product.");
        }

        var normalizedSku = request.Sku.Trim().ToUpperInvariant();
        var skuExists = await _context.ProductVariants.AnyAsync(v => v.Sku == normalizedSku && v.Id != variantId, cancellationToken);
        if (skuExists)
        {
            return Error.Conflict("Variant.DuplicateSku", $"SKU '{normalizedSku}' is already registered.");
        }

        variant.Update(request.Sku, request.Price, request.CompareAtPrice, request.CostPrice, request.WeightKg);
        variant.SetActive(request.IsActive);

        if (request.AttributeValueIds is not null)
        {
            var distinctAttributeValueIds = request.AttributeValueIds.Distinct().ToList();

            if (distinctAttributeValueIds.Count > 0)
            {
                var validationError = await ValidateVariantAttributeValuesAsync(distinctAttributeValueIds, cancellationToken);
                if (validationError is not null)
                {
                    return validationError;
                }

                var softDeletedVariantAttrs = await _context.ProductVariantAttributeValues
                    .IgnoreQueryFilters()
                    .Where(va => va.ProductVariantId == variantId && va.IsDeleted && distinctAttributeValueIds.Contains(va.AttributeValueId))
                    .ToListAsync(cancellationToken);

                foreach (var va in softDeletedVariantAttrs)
                {
                    va.IsDeleted = false;
                    va.DeletedAtUtc = null;
                    va.DeletedBy = null;
                }
            }

            variant.SyncAttributes(distinctAttributeValueIds);
        }

        await _context.SaveChangesAsync(cancellationToken);

        var savedVariant = await _context.ProductVariants
            .AsNoTracking()
            .Include(v => v.VariantAttributes).ThenInclude(va => va.AttributeValue).ThenInclude(av => av.Attribute)
            .FirstAsync(v => v.Id == variant.Id, cancellationToken);

        return Result<ProductVariantDto>.Success(MapToVariantDto(savedVariant));
    }

    public async Task<Result> DeleteVariantAsync(Guid productId, Guid variantId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        var staleCartItems = await _context.CartItems
            .Where(ci => ci.ProductVariantId == variantId)
            .ToListAsync(cancellationToken);
        if (staleCartItems.Count > 0)
        {
            _context.CartItems.RemoveRange(staleCartItems);
        }

        product.RemoveVariant(variantId);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<ProductImageDto>> AddProductImageAsync(Guid productId, Stream stream, string fileName, string contentType, string? altText = null, bool isMain = false, int displayOrder = 0, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        var url = await _fileStorageService.UploadAsync(stream, fileName, contentType, cancellationToken);
        var image = product.AddImage(url, altText, isMain, displayOrder);

        await _context.SaveChangesAsync(cancellationToken);

        return Result<ProductImageDto>.Success(new ProductImageDto(image.Id, image.Url, image.AltText, image.IsMain, image.DisplayOrder));
    }

    public async Task<Result> SetMainImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        product.SetMainImage(imageId);
        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> DeleteProductImageAsync(Guid productId, Guid imageId, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        var image = product.Images.FirstOrDefault(i => i.Id == imageId);
        if (image is not null)
        {
            await _fileStorageService.DeleteAsync(image.Url, cancellationToken);
            product.RemoveImage(imageId);
            await _context.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }

    public async Task<Result> SyncProductSpecificationsAsync(Guid productId, List<SpecificationItemDto> specifications, CancellationToken cancellationToken = default)
    {
        var product = await _context.Products
            .Include(p => p.Specifications)
            .FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);

        if (product is null)
        {
            return Error.NotFound("Product.NotFound", $"Product with id '{productId}' was not found.");
        }

        var valueIds = specifications.Select(s => s.AttributeValueId).Distinct().ToList();
        var attrValues = await _context.AttributeValues
            .AsNoTracking()
            .Include(av => av.Attribute)
            .Where(av => valueIds.Contains(av.Id))
            .ToDictionaryAsync(av => av.Id, cancellationToken);

        var resolvedSpecs = new List<(Guid AttributeId, Guid AttributeValueId, string Group, string Name, string Value, int DisplayOrder)>();
        foreach (var item in specifications)
        {
            if (!attrValues.TryGetValue(item.AttributeValueId, out var attrValue))
            {
                return Error.Validation("Specifications.InvalidValue", $"Attribute value '{item.AttributeValueId}' was not found.");
            }

            if (item.AttributeId != Guid.Empty && attrValue.AttributeId != item.AttributeId)
            {
                return Error.Validation("Specifications.AttributeMismatch", $"Attribute value '{item.AttributeValueId}' does not belong to attribute '{item.AttributeId}'.");
            }

            if (attrValue.Attribute.UsageType == AttributeUsageType.Variant)
            {
                return Error.Validation("Specifications.InvalidUsageType", $"Attribute '{attrValue.Attribute.DisplayName}' is configured only for variants.");
            }

            resolvedSpecs.Add((
                attrValue.AttributeId,
                attrValue.Id,
                attrValue.Attribute.Group,
                attrValue.Attribute.DisplayName,
                attrValue.Value,
                item.DisplayOrder));
        }

        product.SyncSpecifications(resolvedSpecs);

        await _context.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Error?> ValidateVariantAttributeValuesAsync(IEnumerable<Guid> attributeValueIds, CancellationToken cancellationToken)
    {
        var ids = attributeValueIds.Distinct().ToList();
        var values = await _context.AttributeValues
            .AsNoTracking()
            .Include(av => av.Attribute)
            .Where(av => ids.Contains(av.Id))
            .ToListAsync(cancellationToken);

        if (values.Count != ids.Count)
        {
            return Error.Validation("Variant.InvalidAttributeValue", "One or more selected attribute values do not exist.");
        }

        var specOnly = values.FirstOrDefault(v => v.Attribute.UsageType == AttributeUsageType.Specification);
        if (specOnly is not null)
        {
            return Error.Validation("Variant.InvalidUsageType", $"Attribute '{specOnly.Attribute.DisplayName}' is configured only for specifications.");
        }

        return null;
    }

    #region Helper Methods
    private async Task<List<Guid>> GetCategoryWithDescendantsIdsAsync(Guid rootCategoryId, CancellationToken cancellationToken)
    {
        var result = new List<Guid> { rootCategoryId };
        var queue = new Queue<Guid>();
        queue.Enqueue(rootCategoryId);

        var allChildCategories = await _context.Categories
            .AsNoTracking()
            .Where(c => c.ParentCategoryId != null)
            .Select(c => new { c.Id, ParentId = c.ParentCategoryId!.Value })
            .ToListAsync(cancellationToken);

        while (queue.Count > 0)
        {
            var currentId = queue.Dequeue();
            var children = allChildCategories.Where(c => c.ParentId == currentId).Select(c => c.Id);
            foreach (var childId in children)
            {
                if (!result.Contains(childId))
                {
                    result.Add(childId);
                    queue.Enqueue(childId);
                }
            }
        }

        return result;
    }

    private static ProductDetailDto MapToDetailDto(Product product)
    {
        return new ProductDetailDto(
            product.Id,
            product.Name,
            product.Slug,
            product.ShortDescription,
            product.FullDescription,
            product.BasePrice,
            product.Status,
            product.BrandId,
            product.Brand?.Name,
            product.IsFeatured,
            product.MetaTitle,
            product.MetaDescription,
            product.MetaKeywords,
            product.ProductCategories
                .Where(pc => pc.Category is not null)
                .Select(pc => new ProductCategoryDto(
                    pc.CategoryId,
                    pc.Category.Name,
                    pc.Category.Slug,
                    pc.IsPrimary)).ToList(),
            product.Variants.Select(MapToVariantDto).ToList(),
            product.Images.OrderBy(i => !i.IsMain).ThenBy(i => i.DisplayOrder).Select(i => new ProductImageDto(
                i.Id,
                i.Url,
                i.AltText,
                i.IsMain,
                i.DisplayOrder)).ToList(),
            product.Specifications.OrderBy(s => s.DisplayOrder).Select(s => new ProductSpecificationDto(
                s.Id,
                s.AttributeId,
                s.AttributeValueId,
                s.Group,
                s.Name,
                s.Value,
                s.DisplayOrder)).ToList(),
            product.CreatedAtUtc);
    }

    private static ProductVariantDto MapToVariantDto(ProductVariant variant)
    {
        return new ProductVariantDto(
            variant.Id,
            variant.Sku,
            variant.Price,
            variant.CompareAtPrice,
            variant.CostPrice,
            variant.WeightKg,
            variant.IsActive,
            variant.VariantAttributes
                .Where(va => va.AttributeValue is not null && va.AttributeValue.Attribute is not null)
                .Select(va => new VariantAttributeValueDto(
                    va.AttributeValue.AttributeId,
                    va.AttributeValue.Attribute.Name,
                    va.AttributeValueId,
                    va.AttributeValue.Value)).ToList());
    }
    #endregion
}
