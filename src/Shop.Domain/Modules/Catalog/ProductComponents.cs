using Shop.Domain.Common;

namespace Shop.Domain.Modules.Catalog;

public class ProductVariant : Entity<Guid>, IConcurrencyToken, ISoftDeletable, IProvenanceEntity
{
    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public decimal? CompareAtPrice { get; private set; }
    public decimal? CostPrice { get; private set; }
    public double WeightKg { get; private set; } = 0;
    public bool IsActive { get; private set; } = true;
    public byte[]? RowVersion { get; set; }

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

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Product Product { get; private set; } = null!;

    private readonly List<ProductVariantAttributeValue> _variantAttributes = new();
    public IReadOnlyCollection<ProductVariantAttributeValue> VariantAttributes => _variantAttributes;

    private ProductVariant() { }

    public ProductVariant(
        Guid id,
        Guid productId,
        string sku,
        decimal price,
        decimal? compareAtPrice = null,
        decimal? costPrice = null,
        double weightKg = 0) : base(id)
    {
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("SKU is required.", nameof(sku));
        if (price < 0) throw new ArgumentException("Price cannot be negative.", nameof(price));

        ProductId = productId;
        Sku = sku.Trim().ToUpperInvariant();
        Price = price;
        CompareAtPrice = compareAtPrice;
        CostPrice = costPrice;
        WeightKg = weightKg;
        IsActive = true;
    }

    public void Update(
        string sku,
        decimal price,
        decimal? compareAtPrice,
        decimal? costPrice,
        double weightKg)
    {
        if (string.IsNullOrWhiteSpace(sku)) throw new ArgumentException("SKU is required.", nameof(sku));
        if (price < 0) throw new ArgumentException("Price cannot be negative.", nameof(price));

        Sku = sku.Trim().ToUpperInvariant();
        Price = price;
        CompareAtPrice = compareAtPrice;
        CostPrice = costPrice;
        WeightKg = weightKg;
    }

    public void AddAttributeValue(Guid attributeValueId)
    {
        if (_variantAttributes.All(va => va.AttributeValueId != attributeValueId))
        {
            _variantAttributes.Add(new ProductVariantAttributeValue(Id, attributeValueId));
        }
    }

    public void SyncAttributes(IEnumerable<Guid> attributeValueIds)
    {
        var desired = attributeValueIds.Distinct().ToHashSet();

        _variantAttributes.RemoveAll(va => !desired.Contains(va.AttributeValueId));

        foreach (var id in desired)
        {
            if (_variantAttributes.All(va => va.AttributeValueId != id))
            {
                _variantAttributes.Add(new ProductVariantAttributeValue(Id, id));
            }
        }
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
    }
}

public class ProductVariantAttributeValue : ISoftDeletable
{
    public Guid ProductVariantId { get; private set; }
    public Guid AttributeValueId { get; private set; }

    public ProductVariant ProductVariant { get; private set; } = null!;
    public AttributeValue AttributeValue { get; private set; } = null!;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private ProductVariantAttributeValue() { }

    public ProductVariantAttributeValue(Guid productVariantId, Guid attributeValueId)
    {
        ProductVariantId = productVariantId;
        AttributeValueId = attributeValueId;
    }
}

public class ProductImage : Entity<Guid>, ISoftDeletable, IProvenanceEntity
{
    public Guid ProductId { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public string? AltText { get; private set; }
    public int DisplayOrder { get; private set; } = 0;
    public bool IsMain { get; private set; } = false;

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

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Product Product { get; private set; } = null!;

    private ProductImage() { }

    public ProductImage(Guid id, Guid productId, string url, string? altText = null, bool isMain = false, int displayOrder = 0) : base(id)
    {
        if (string.IsNullOrWhiteSpace(url)) throw new ArgumentException("Image URL is required.", nameof(url));

        ProductId = productId;
        Url = url.Trim();
        AltText = altText?.Trim();
        IsMain = isMain;
        DisplayOrder = displayOrder;
    }

    public void SetMain(bool isMain)
    {
        IsMain = isMain;
    }

    public void SetDisplayOrder(int displayOrder)
    {
        DisplayOrder = displayOrder;
    }
}

public class ProductSpecification : Entity<Guid>, ISoftDeletable
{
    public Guid ProductId { get; private set; }
    public Guid? AttributeId { get; private set; }
    public Guid? AttributeValueId { get; private set; }
    public string Group { get; private set; } = "General";
    public string Name { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public int DisplayOrder { get; private set; } = 0;

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public Product Product { get; private set; } = null!;
    public ProductAttribute? Attribute { get; private set; }
    public AttributeValue? AttributeValue { get; private set; }

    private ProductSpecification() { }

    public ProductSpecification(Guid id, Guid productId, string group, string name, string value, int displayOrder = 0) : base(id)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Specification name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Specification value is required.", nameof(value));

        ProductId = productId;
        Group = string.IsNullOrWhiteSpace(group) ? "General" : group.Trim();
        Name = name.Trim();
        Value = value.Trim();
        DisplayOrder = displayOrder;
    }

    public ProductSpecification(
        Guid id,
        Guid productId,
        Guid attributeId,
        Guid attributeValueId,
        string group,
        string name,
        string value,
        int displayOrder = 0) : this(id, productId, group, name, value, displayOrder)
    {
        AttributeId = attributeId;
        AttributeValueId = attributeValueId;
    }

    public void Update(string group, string name, string value, int displayOrder)
    {
        Group = string.IsNullOrWhiteSpace(group) ? "General" : group.Trim();
        Name = name.Trim();
        Value = value.Trim();
        DisplayOrder = displayOrder;
    }
}

public class ProductCategory : ISoftDeletable
{
    public Guid ProductId { get; private set; }
    public Guid CategoryId { get; private set; }
    public bool IsPrimary { get; private set; } = false;

    public Product Product { get; private set; } = null!;
    public Category Category { get; private set; } = null!;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private ProductCategory() { }

    public ProductCategory(Guid productId, Guid categoryId, bool isPrimary = false)
    {
        ProductId = productId;
        CategoryId = categoryId;
        IsPrimary = isPrimary;
    }

    public void SetPrimary(bool isPrimary)
    {
        IsPrimary = isPrimary;
    }
}
