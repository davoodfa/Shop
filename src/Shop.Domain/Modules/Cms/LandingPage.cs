using Shop.Domain.Common;

namespace Shop.Domain.Modules.Cms;

public class LandingPage : Entity<Guid>, ISoftDeletable
{
    public string Slug { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Language { get; private set; } = "fa";
    public string? HeroTitle { get; private set; }
    public string? HeroSubtitle { get; private set; }
    public string? HeroImageUrl { get; private set; }
    public string? CtaText { get; private set; }
    public string? CtaUrl { get; private set; }
    public string? CustomCss { get; private set; }
    public string ContentHtml { get; private set; } = string.Empty;
    public bool IsPublished { get; private set; } = true;
    public DateTime? StartDateUtc { get; private set; }
    public DateTime? EndDateUtc { get; private set; }

    // SEO properties
    public string? MetaTitle { get; private set; }
    public string? MetaDescription { get; private set; }
    public string? CanonicalUrl { get; private set; }
    public bool RobotsNoIndex { get; private set; }

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private LandingPage() { }

    public static LandingPage Create(
        string slug,
        string title,
        string language = "fa",
        string? heroTitle = null,
        string? heroSubtitle = null,
        string? heroImageUrl = null,
        string? ctaText = null,
        string? ctaUrl = null,
        string? customCss = null,
        string contentHtml = "",
        bool isPublished = true,
        DateTime? startDateUtc = null,
        DateTime? endDateUtc = null,
        string? metaTitle = null,
        string? metaDescription = null,
        string? canonicalUrl = null,
        bool robotsNoIndex = false)
    {
        return new LandingPage
        {
            Id = Guid.NewGuid(),
            Slug = slug.Trim().ToLowerInvariant(),
            Title = title.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            HeroTitle = heroTitle?.Trim(),
            HeroSubtitle = heroSubtitle?.Trim(),
            HeroImageUrl = heroImageUrl?.Trim(),
            CtaText = ctaText?.Trim(),
            CtaUrl = ctaUrl?.Trim(),
            CustomCss = customCss?.Trim(),
            ContentHtml = contentHtml,
            IsPublished = isPublished,
            StartDateUtc = startDateUtc,
            EndDateUtc = endDateUtc,
            MetaTitle = metaTitle?.Trim(),
            MetaDescription = metaDescription?.Trim(),
            CanonicalUrl = canonicalUrl?.Trim(),
            RobotsNoIndex = robotsNoIndex,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string title,
        string? heroTitle,
        string? heroSubtitle,
        string? heroImageUrl,
        string? ctaText,
        string? ctaUrl,
        string? customCss,
        string contentHtml,
        bool isPublished,
        DateTime? startDateUtc,
        DateTime? endDateUtc,
        string? metaTitle,
        string? metaDescription,
        string? canonicalUrl,
        bool robotsNoIndex,
        string language)
    {
        Title = title.Trim();
        HeroTitle = heroTitle?.Trim();
        HeroSubtitle = heroSubtitle?.Trim();
        HeroImageUrl = heroImageUrl?.Trim();
        CtaText = ctaText?.Trim();
        CtaUrl = ctaUrl?.Trim();
        CustomCss = customCss?.Trim();
        ContentHtml = contentHtml;
        IsPublished = isPublished;
        StartDateUtc = startDateUtc;
        EndDateUtc = endDateUtc;
        MetaTitle = metaTitle?.Trim();
        MetaDescription = metaDescription?.Trim();
        CanonicalUrl = canonicalUrl?.Trim();
        RobotsNoIndex = robotsNoIndex;
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
