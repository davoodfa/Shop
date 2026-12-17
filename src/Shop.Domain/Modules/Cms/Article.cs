using System.Text.Json.Serialization;
using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ArticleStatus
{
    Draft = 0,
    Published = 1,
    Scheduled = 2,
    Archived = 3
}

public class Article : Entity<Guid>, ISoftDeletable, IProvenanceEntity
{
    public string Title { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public string? FeaturedImageUrl { get; private set; }
    public string? ImageAlt { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string? Tags { get; private set; } // Comma separated tags
    public string Author { get; private set; } = "تحریریه فروشگاه";
    public int ReadingTimeMinutes { get; private set; } = 5;
    public ArticleStatus Status { get; private set; } = ArticleStatus.Draft;
    public DateTime? PublishedAtUtc { get; private set; }
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }
    public string? CanonicalUrl { get; private set; }
    public string Language { get; private set; } = "fa";
    public int ViewCount { get; private set; } = 0;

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

    private Article() { }

    public static Article Create(
        string title,
        string slug,
        string summary,
        string content,
        string? featuredImageUrl = null,
        string? imageAlt = null,
        string category = "عمومی",
        string? tags = null,
        string author = "تحریریه فروشگاه",
        int readingTimeMinutes = 5,
        ArticleStatus status = ArticleStatus.Draft,
        DateTime? publishedAtUtc = null,
        string? metaTitle = null,
        string? metaDescription = null,
        string? canonicalUrl = null,
        string language = "fa")
    {
        var cleanSlug = slug.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        if (status == ArticleStatus.Published && publishedAtUtc == null)
        {
            publishedAtUtc = now;
        }

        return new Article
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Slug = cleanSlug,
            Summary = summary?.Trim() ?? string.Empty,
            Content = content ?? string.Empty,
            FeaturedImageUrl = string.IsNullOrWhiteSpace(featuredImageUrl) ? null : featuredImageUrl.Trim(),
            ImageAlt = string.IsNullOrWhiteSpace(imageAlt) ? null : imageAlt.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "عمومی" : category.Trim(),
            Tags = string.IsNullOrWhiteSpace(tags) ? null : tags.Trim(),
            Author = string.IsNullOrWhiteSpace(author) ? "تحریریه فروشگاه" : author.Trim(),
            ReadingTimeMinutes = readingTimeMinutes > 0 ? readingTimeMinutes : 3,
            Status = status,
            PublishedAtUtc = publishedAtUtc,
            MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? null : metaTitle.Trim(),
            MetaDescription = string.IsNullOrWhiteSpace(metaDescription) ? null : metaDescription.Trim(),
            CanonicalUrl = string.IsNullOrWhiteSpace(canonicalUrl) ? null : canonicalUrl.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            CreatedAtUtc = now
        };
    }

    public void Update(
        string title,
        string slug,
        string summary,
        string content,
        string? featuredImageUrl,
        string? imageAlt,
        string category,
        string? tags,
        string author,
        int readingTimeMinutes,
        ArticleStatus status,
        DateTime? publishedAtUtc,
        string? metaTitle,
        string? metaDescription,
        string? canonicalUrl,
        string language)
    {
        Title = title.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        Summary = summary?.Trim() ?? string.Empty;
        Content = content ?? string.Empty;
        FeaturedImageUrl = string.IsNullOrWhiteSpace(featuredImageUrl) ? null : featuredImageUrl.Trim();
        ImageAlt = string.IsNullOrWhiteSpace(imageAlt) ? null : imageAlt.Trim();
        Category = string.IsNullOrWhiteSpace(category) ? "عمومی" : category.Trim();
        Tags = string.IsNullOrWhiteSpace(tags) ? null : tags.Trim();
        Author = string.IsNullOrWhiteSpace(author) ? "تحریریه فروشگاه" : author.Trim();
        ReadingTimeMinutes = readingTimeMinutes > 0 ? readingTimeMinutes : 3;
        
        var previousStatus = Status;
        Status = status;

        if (status == ArticleStatus.Published)
        {
            PublishedAtUtc = publishedAtUtc ?? PublishedAtUtc ?? DateTime.UtcNow;
        }
        else
        {
            PublishedAtUtc = publishedAtUtc;
        }

        MetaTitle = string.IsNullOrWhiteSpace(metaTitle) ? null : metaTitle.Trim();
        MetaDescription = string.IsNullOrWhiteSpace(metaDescription) ? null : metaDescription.Trim();
        CanonicalUrl = string.IsNullOrWhiteSpace(canonicalUrl) ? null : canonicalUrl.Trim();
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void SetStatus(ArticleStatus status, DateTime? publishedAtUtc = null)
    {
        Status = status;
        if (status == ArticleStatus.Published)
        {
            PublishedAtUtc = publishedAtUtc ?? PublishedAtUtc ?? DateTime.UtcNow;
        }
        else if (status == ArticleStatus.Draft)
        {
            PublishedAtUtc = null;
        }
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public void IncrementViewCount()
    {
        ViewCount++;
    }
}
