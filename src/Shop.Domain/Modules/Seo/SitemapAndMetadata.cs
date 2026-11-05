using Shop.Domain.Common;

namespace Shop.Domain.Modules.Seo;

public class SitemapEntry : Entity<Guid>, ISoftDeletable
{
    public string Url { get; private set; } = string.Empty;
    public decimal Priority { get; private set; } = 0.8m; // 0.0 - 1.0
    public string ChangeFrequency { get; private set; } = "weekly"; // always, hourly, daily, weekly, monthly, yearly, never
    public DateTime LastModifiedUtc { get; private set; } = DateTime.UtcNow;
    public bool IsActive { get; private set; } = true;
    public bool IsCustom { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private SitemapEntry() { }

    public static SitemapEntry Create(
        string url,
        decimal priority = 0.8m,
        string changeFrequency = "weekly",
        bool isActive = true,
        bool isCustom = true)
    {
        return new SitemapEntry
        {
            Id = Guid.NewGuid(),
            Url = url.Trim(),
            Priority = Math.Clamp(priority, 0.0m, 1.0m),
            ChangeFrequency = string.IsNullOrWhiteSpace(changeFrequency) ? "weekly" : changeFrequency.Trim().ToLowerInvariant(),
            LastModifiedUtc = DateTime.UtcNow,
            IsActive = isActive,
            IsCustom = isCustom,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(string url, decimal priority, string changeFrequency, bool isActive)
    {
        Url = url.Trim();
        Priority = Math.Clamp(priority, 0.0m, 1.0m);
        ChangeFrequency = string.IsNullOrWhiteSpace(changeFrequency) ? "weekly" : changeFrequency.Trim().ToLowerInvariant();
        IsActive = isActive;
        LastModifiedUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}

public class SeoMetadata : Entity<Guid>, ISoftDeletable
{
    public string RoutePattern { get; private set; } = string.Empty; // e.g. /products, /contact, /about
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? Keywords { get; private set; }
    public string? OgTitle { get; private set; }
    public string? OgDescription { get; private set; }
    public string? OgImage { get; private set; }
    public string? CanonicalUrl { get; private set; }
    public string Robots { get; private set; } = "index, follow";
    public string Language { get; private set; } = "fa";
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private SeoMetadata() { }

    public static SeoMetadata Create(
        string routePattern,
        string title,
        string description,
        string? keywords = null,
        string? ogTitle = null,
        string? ogDescription = null,
        string? ogImage = null,
        string? canonicalUrl = null,
        string robots = "index, follow",
        string language = "fa",
        bool isActive = true)
    {
        return new SeoMetadata
        {
            Id = Guid.NewGuid(),
            RoutePattern = routePattern.Trim().ToLowerInvariant(),
            Title = title.Trim(),
            Description = description.Trim(),
            Keywords = keywords?.Trim(),
            OgTitle = ogTitle?.Trim(),
            OgDescription = ogDescription?.Trim(),
            OgImage = ogImage?.Trim(),
            CanonicalUrl = canonicalUrl?.Trim(),
            Robots = string.IsNullOrWhiteSpace(robots) ? "index, follow" : robots.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string routePattern,
        string title,
        string description,
        string? keywords,
        string? ogTitle,
        string? ogDescription,
        string? ogImage,
        string? canonicalUrl,
        string robots,
        string language,
        bool isActive)
    {
        RoutePattern = routePattern.Trim().ToLowerInvariant();
        Title = title.Trim();
        Description = description.Trim();
        Keywords = keywords?.Trim();
        OgTitle = ogTitle?.Trim();
        OgDescription = ogDescription?.Trim();
        OgImage = ogImage?.Trim();
        CanonicalUrl = canonicalUrl?.Trim();
        Robots = string.IsNullOrWhiteSpace(robots) ? "index, follow" : robots.Trim();
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        IsActive = isActive;
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
