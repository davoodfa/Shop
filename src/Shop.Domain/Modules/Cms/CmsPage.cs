using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

public class CmsPage : Entity<Guid>, ISoftDeletable, IProvenanceEntity
{
    public string Slug { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string Language { get; private set; } = "fa";
    public bool IsPublished { get; private set; }
    public DateTime? PublishedAtUtc { get; private set; }
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }
    public string? CanonicalUrl { get; private set; }
    public bool RobotsNoIndex { get; private set; }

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

    private CmsPage() { }

    public static CmsPage Create(
        string slug,
        string title,
        string content,
        string language = "fa",
        bool isPublished = true,
        string? metaTitle = null,
        string? metaDescription = null,
        string? canonicalUrl = null,
        bool robotsNoIndex = false)
    {
        var page = new CmsPage
        {
            Id = Guid.NewGuid(),
            Slug = slug.Trim().ToLowerInvariant(),
            Title = title.Trim(),
            Content = content,
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            IsPublished = isPublished,
            PublishedAtUtc = isPublished ? DateTime.UtcNow : null,
            MetaTitle = metaTitle?.Trim(),
            MetaDescription = metaDescription?.Trim(),
            CanonicalUrl = canonicalUrl?.Trim(),
            RobotsNoIndex = robotsNoIndex,
            CreatedAtUtc = DateTime.UtcNow
        };

        return page;
    }

    public void Update(
        string title,
        string content,
        string? metaTitle,
        string? metaDescription,
        string? canonicalUrl,
        bool robotsNoIndex,
        string language)
    {
        Title = title.Trim();
        Content = content;
        MetaTitle = metaTitle?.Trim();
        MetaDescription = metaDescription?.Trim();
        CanonicalUrl = canonicalUrl?.Trim();
        RobotsNoIndex = robotsNoIndex;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetPublished(bool published)
    {
        IsPublished = published;
        if (published && PublishedAtUtc == null)
        {
            PublishedAtUtc = DateTime.UtcNow;
        }
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
