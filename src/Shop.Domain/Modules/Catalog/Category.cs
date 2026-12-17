using Shop.Domain.Common;

namespace Shop.Domain.Modules.Catalog;

public class Category : Entity<Guid>, IAuditableEntity, ISoftDeletable, IProvenanceEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? ImageUrl { get; private set; }
    public Guid? ParentCategoryId { get; private set; }
    public int DisplayOrder { get; private set; } = 0;
    public bool IsActive { get; private set; } = true;

    // Provenance
    public DataOrigin DataOrigin { get; set; } = DataOrigin.Administrator;
    public Guid? SeedBatchId { get; set; }
    public bool IsSystemProtected { get; set; } = false;

    // Navigation
    public Category? ParentCategory { get; private set; }
    private readonly List<Category> _subCategories = new();
    public IReadOnlyCollection<Category> SubCategories => _subCategories;

    private readonly List<ProductCategory> _productCategories = new();
    public IReadOnlyCollection<ProductCategory> ProductCategories => _productCategories;

    // Auditing
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? LastModifiedAtUtc { get; set; }
    public string? LastModifiedBy { get; set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    public void SetProvenance(DataOrigin origin, Guid? seedBatchId = null, bool isProtected = false)
    {
        DataOrigin = origin;
        SeedBatchId = seedBatchId;
        IsSystemProtected = isProtected;
    }

    private Category() { }

    public static Category Create(
        string name,
        string slug,
        string? description = null,
        string? imageUrl = null,
        Guid? parentCategoryId = null,
        int displayOrder = 0)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("Category slug is required.", nameof(slug));

        return new Category
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Slug = slug.Trim().ToLowerInvariant(),
            Description = description?.Trim(),
            ImageUrl = imageUrl?.Trim(),
            ParentCategoryId = parentCategoryId,
            DisplayOrder = displayOrder,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string name,
        string slug,
        string? description,
        string? imageUrl,
        Guid? parentCategoryId,
        int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("Category slug is required.", nameof(slug));
        if (parentCategoryId == Id) throw new InvalidOperationException("A category cannot be its own parent.");

        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Description = description?.Trim();
        ImageUrl = imageUrl?.Trim();
        ParentCategoryId = parentCategoryId;
        DisplayOrder = displayOrder;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetImageUrl(string? imageUrl)
    {
        ImageUrl = imageUrl?.Trim();
        LastModifiedAtUtc = DateTime.UtcNow;
    }

    public void SetDisplayOrder(int displayOrder)
    {
        DisplayOrder = displayOrder;
        LastModifiedAtUtc = DateTime.UtcNow;
    }
}
