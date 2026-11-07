using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

public class Banner : Entity<Guid>, ISoftDeletable, IProvenanceEntity
{
    public string Title { get; private set; } = string.Empty;
    public string? Subtitle { get; private set; }
    public string ImageUrl { get; private set; } = string.Empty;
    public string? LinkUrl { get; private set; }
    public string Slot { get; private set; } = "HomeHero"; // HomeHero, HomeTop, HomeMid, HomeBottom, Sidebar, CategoryHeader
    public int DisplayOrder { get; private set; }
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }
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

    private Banner() { }

    public static Banner Create(
        string title,
        string? subtitle,
        string imageUrl,
        string? linkUrl,
        string slot = "HomeHero",
        int displayOrder = 0,
        DateTime? startDateUtc = null,
        DateTime? endDateUtc = null,
        bool isActive = true,
        string language = "fa")
    {
        return new Banner
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Subtitle = subtitle?.Trim(),
            ImageUrl = imageUrl.Trim(),
            LinkUrl = linkUrl?.Trim(),
            Slot = string.IsNullOrWhiteSpace(slot) ? "HomeHero" : slot.Trim(),
            DisplayOrder = displayOrder,
            StartDateUtc = startDateUtc,
            EndDateUtc = endDateUtc,
            IsActive = isActive,
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string title,
        string? subtitle,
        string imageUrl,
        string? linkUrl,
        string slot,
        int displayOrder,
        DateTime? startDateUtc,
        DateTime? endDateUtc,
        bool isActive,
        string language)
    {
        Title = title.Trim();
        Subtitle = subtitle?.Trim();
        ImageUrl = imageUrl.Trim();
        LinkUrl = linkUrl?.Trim();
        Slot = string.IsNullOrWhiteSpace(slot) ? "HomeHero" : slot.Trim();
        DisplayOrder = displayOrder;
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        IsActive = isActive;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public bool IsCurrentlyActive(DateTime utcNow)
    {
        if (!IsActive) return false;
        if (StartDateUtc.HasValue && utcNow < StartDateUtc.Value) return false;
        if (EndDateUtc.HasValue && utcNow > EndDateUtc.Value) return false;
        return true;
    }
}
