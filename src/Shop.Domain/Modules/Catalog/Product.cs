using Shop.Domain.Common;

namespace Shop.Domain.Modules.Catalog;

public class Product : AggregateRoot<Guid>, IAuditableEntity, ISoftDeletable, IProvenanceEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? ShortDescription { get; private set; }
    public string? FullDescription { get; private set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Draft;
    public Guid? BrandId { get; private set; }
    public decimal BasePrice { get; private set; }
    public bool IsFeatured { get; private set; } = false;

    // Provenance
    public DataOrigin DataOrigin { get; set; } = DataOrigin.Administrator;
    public Guid? SeedBatchId { get; set; }
    public bool IsSystemProtected { get; set; } = false;

    public void SetProvenance(DataOrigin origin, Guid? seedBatchId = null, bool isProtected = false)
    {
        DataOrigin = origin;
        SeedBatchId = seedBatchId;
        IsSystemProtected = isProtected;
    }

    // SEO
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }
    public string? MetaKeywords { get; private set; }

    // Navigation
    public Brand? Brand { get; private set; }

    private readonly List<ProductCategory> _productCategories = new();
    public IReadOnlyCollection<ProductCategory> ProductCategories => _productCategories;

    private readonly List<ProductVariant> _variants = new();
    public IReadOnlyCollection<ProductVariant> Variants => _variants;

    private readonly List<ProductImage> _images = new();
    public IReadOnlyCollection<ProductImage> Images => _images;

    private readonly List<ProductSpecification> _specifications = new();
    public IReadOnlyCollection<ProductSpecification> Specifications => _specifications;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private Product() { }

    public static Product Create(
        string name,
        string slug,
        decimal basePrice,
        string? shortDescription = null,
        string? fullDescription = null,
        Guid? brandId = null,
        bool isFeatured = false,
        string? metaTitle = null,
        string? metaDescription = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("Product slug is required.", nameof(slug));
        if (basePrice < 0) throw new ArgumentException("Base price cannot be negative.", nameof(basePrice));

        return new Product
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Slug = slug.Trim().ToLowerInvariant(),
            BasePrice = basePrice,
            ShortDescription = shortDescription?.Trim(),
            FullDescription = fullDescription?.Trim(),
            BrandId = brandId,
            Status = ProductStatus.Draft,
            IsFeatured = isFeatured,
            MetaTitle = metaTitle?.Trim(),
            MetaDescription = metaDescription?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void UpdateDetails(
        string name,
        string slug,
        decimal basePrice,
        string? shortDescription,
        string? fullDescription,
        Guid? brandId,
        bool isFeatured,
        string? metaTitle,
        string? metaDescription,
        string? metaKeywords)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("Product slug is required.", nameof(slug));
        if (basePrice < 0) throw new ArgumentException("Base price cannot be negative.", nameof(basePrice));

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        BasePrice = basePrice;
        ShortDescription = shortDescription?.Trim();
        FullDescription = fullDescription?.Trim();
        BrandId = brandId;
        IsFeatured = isFeatured;
        MetaTitle = metaTitle?.Trim();
        MetaDescription = metaDescription?.Trim();
        MetaKeywords = metaKeywords?.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetStatus(ProductStatus status)
    {
        Status = status;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void Publish() => SetStatus(ProductStatus.Published);
    public void Unpublish() => SetStatus(ProductStatus.Draft);
    public void Archive() => SetStatus(ProductStatus.Archived);

    #region Categories
    public void AddCategory(Guid categoryId, bool isPrimary = false)
    {
        if (_productCategories.All(pc => pc.CategoryId != categoryId))
        {
            if (isPrimary)
            {
                foreach (var pc in _productCategories) pc.SetPrimary(false);
            }
            _productCategories.Add(new ProductCategory(Id, categoryId, isPrimary));
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }

    public void SyncCategories(IEnumerable<(Guid CategoryId, bool IsPrimary)> categories)
    {
        var desired = categories
            .GroupBy(c => c.CategoryId)
            .ToDictionary(g => g.Key, g => g.Any(x => x.IsPrimary));

        _productCategories.RemoveAll(pc => !desired.ContainsKey(pc.CategoryId));

        foreach (var (categoryId, isPrimary) in desired)
        {
            var existing = _productCategories.FirstOrDefault(pc => pc.CategoryId == categoryId);
            if (existing is not null)
            {
                existing.SetPrimary(isPrimary);
            }
            else
            {
                _productCategories.Add(new ProductCategory(Id, categoryId, isPrimary));
            }
        }

        LastModifiedAtUtc = DateTime.UtcNow;
    }
    #endregion

    #region Variants
    public ProductVariant AddVariant(
        string sku,
        decimal price,
        decimal? compareAtPrice = null,
        decimal? costPrice = null,
        double weightKg = 0)
    {
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("SKU is required.", nameof(sku));

        var normalizedSku = sku.Trim().ToUpperInvariant();
        if (_variants.Any(v => v.Sku == normalizedSku))
        {
            throw new InvalidOperationException($"A variant with SKU '{normalizedSku}' already exists for this product.");
        }

        var variant = new ProductVariant(Guid.NewGuid(), Id, normalizedSku, price, compareAtPrice, costPrice, weightKg);
        _variants.Add(variant);
        LastModifiedAtUtc = DateTime.UtcNow;
        return variant;
    }

    public void RemoveVariant(Guid variantId)
    {
        var existing = _variants.FirstOrDefault(v => v.Id == variantId);
        if (existing is not null)
        {
            _variants.Remove(existing);
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }
    #endregion

    #region Images
    public ProductImage AddImage(string url, string? altText = null, bool isMain = false, int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("Image URL is required.", nameof(url));

        if (isMain || _images.Count == 0)
        {
            foreach (var img in _images) img.SetMain(false);
            isMain = true;
        }

        var image = new ProductImage(Guid.NewGuid(), Id, url, altText, isMain, displayOrder);
        _images.Add(image);
        LastModifiedAtUtc = DateTime.UtcNow;
        return image;
    }

    public void RemoveImage(Guid imageId)
    {
        var existing = _images.FirstOrDefault(i => i.Id == imageId);
        if (existing is not null)
        {
            var wasMain = existing.IsMain;
            _images.Remove(existing);

            if (wasMain && _images.Count > 0)
            {
                _images[0].SetMain(true);
            }
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }

    public void SetMainImage(Guid imageId)
    {
        var target = _images.FirstOrDefault(i => i.Id == imageId);
        if (target is not null)
        {
            foreach (var img in _images) img.SetMain(false);
            target.SetMain(true);
            LastModifiedAtUtc = DateTime.UtcNow;
        }
    }
    #endregion

    #region Specifications
    public ProductSpecification AddSpecification(string group, string name, string value, int displayOrder = 0)
    {
        var spec = new ProductSpecification(Guid.NewGuid(), Id, group, name, value, displayOrder);
        _specifications.Add(spec);
        LastModifiedAtUtc = DateTime.UtcNow;
        return spec;
    }

    public void SyncSpecifications(IEnumerable<(string Group, string Name, string Value, int DisplayOrder)> specs)
    {
        _specifications.Clear();
        foreach (var (group, name, value, displayOrder) in specs)
        {
            _specifications.Add(new ProductSpecification(Guid.NewGuid(), Id, group, name, value, displayOrder));
        }
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SyncSpecifications(IEnumerable<(Guid AttributeId, Guid AttributeValueId, string Group, string Name, string Value, int DisplayOrder)> specs)
    {
        _specifications.Clear();
        foreach (var (attributeId, attributeValueId, group, name, value, displayOrder) in specs)
        {
            _specifications.Add(new ProductSpecification(Guid.NewGuid(), Id, attributeId, attributeValueId, group, name, value, displayOrder));
        }
        LastModifiedAtUtc = DateTime.UtcNow;
    }
    #endregion
}
