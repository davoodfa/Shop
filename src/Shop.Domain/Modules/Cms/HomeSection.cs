using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

public class HomeSection : Entity<Guid>, ISoftDeletable, IProvenanceEntity
{
    public string SectionType { get; private set; } = "HeroSlider"; // HeroSlider, FeaturedCategories, ProductCarousel, BannerGrid, CustomHtml, FeaturesGrid
    public string Title { get; private set; } = string.Empty;
    public string? Subtitle { get; private set; }
    public string ConfigJson { get; private set; } = "{}"; // JSON configuration for query source, banners, category IDs, or custom HTML
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string Language { get; private set; } = "fa";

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

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private HomeSection() { }

    public static HomeSection Create(
        string sectionType,
        string title,
        string? subtitle = null,
        string configJson = "{}",
        int displayOrder = 0,
        bool isActive = true,
        string language = "fa")
    {
        return new HomeSection
        {
            Id = Guid.NewGuid(),
            SectionType = sectionType.Trim(),
            Title = title.Trim(),
            Subtitle = subtitle?.Trim(),
            ConfigJson = string.IsNullOrWhiteSpace(configJson) ? "{}" : configJson.Trim(),
            DisplayOrder = displayOrder,
            IsActive = isActive,
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string sectionType,
        string title,
        string? subtitle,
        string configJson,
        int displayOrder,
        bool isActive,
        string language)
    {
        SectionType = sectionType.Trim();
        Title = title.Trim();
        Subtitle = subtitle?.Trim();
        ConfigJson = string.IsNullOrWhiteSpace(configJson) ? "{}" : configJson.Trim();
        DisplayOrder = displayOrder;
        IsActive = isActive;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetOrder(int displayOrder)
    {
        DisplayOrder = displayOrder;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
