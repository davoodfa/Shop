using Shop.Domain.Common;

namespace Shop.Domain.Modules.Seo;

public class SeoTemplate : Entity<Guid>, ISoftDeletable
{
    public string EntityType { get; private set; } = "Global"; // Global, Product, Category, Page, Brand, LandingPage
    public string TitlePattern { get; private set; } = "{Title} | فروشگاه اینترنتی مدرن";
    public string DescriptionPattern { get; private set; } = "{Description}";
    public string? KeywordsPattern { get; private set; }
    public string? OgImagePattern { get; private set; }
    public string Language { get; private set; } = "fa";
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    // Soft delete
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAtUtc { get; set; }
    public string? DeletedBy { get; set; }

    private SeoTemplate() { }

    public static SeoTemplate Create(
        string entityType,
        string titlePattern,
        string descriptionPattern,
        string? keywordsPattern = null,
        string? ogImagePattern = null,
        string language = "fa",
        bool isActive = true)
    {
        return new SeoTemplate
        {
            Id = Guid.NewGuid(),
            EntityType = entityType.Trim(),
            TitlePattern = titlePattern.Trim(),
            DescriptionPattern = descriptionPattern.Trim(),
            KeywordsPattern = keywordsPattern?.Trim(),
            OgImagePattern = ogImagePattern?.Trim(),
            Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant(),
            IsActive = isActive,
            CreatedAtUtc = DateTime.UtcNow
        };
    }

    public void Update(
        string entityType,
        string titlePattern,
        string descriptionPattern,
        string? keywordsPattern,
        string? ogImagePattern,
        string language,
        bool isActive)
    {
        EntityType = entityType.Trim();
        TitlePattern = titlePattern.Trim();
        DescriptionPattern = descriptionPattern.Trim();
        KeywordsPattern = keywordsPattern?.Trim();
        OgImagePattern = ogImagePattern?.Trim();
        Language = string.IsNullOrWhiteSpace(language) ? "fa" : language.Trim().ToLowerInvariant();
        IsActive = isActive;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public (string Title, string Description) Apply(IReadOnlyDictionary<string, string> tokens)
    {
        var title = TitlePattern;
        var desc = DescriptionPattern;

        foreach (var (key, value) in tokens)
        {
            var placeholder = "{" + key + "}";
            title = title.Replace(placeholder, value ?? string.Empty);
            desc = desc.Replace(placeholder, value ?? string.Empty);
        }

        return (title, desc);
    }
}
