using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Seo;

namespace Shop.Infrastructure.Persistence.Configurations;

public class UrlRedirectConfiguration : IEntityTypeConfiguration<UrlRedirect>
{
    public void Configure(EntityTypeBuilder<UrlRedirect> builder)
    {
        builder.ToTable("UrlRedirects");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.SourcePath).IsRequired().HasMaxLength(1000);
        builder.Property(r => r.TargetPath).IsRequired().HasMaxLength(1000);
        builder.Property(r => r.Notes).HasMaxLength(500);

        builder.HasIndex(r => r.SourcePath).IsUnique();
        builder.HasIndex(r => r.IsActive);
    }
}

public class SeoTemplateConfiguration : IEntityTypeConfiguration<SeoTemplate>
{
    public void Configure(EntityTypeBuilder<SeoTemplate> builder)
    {
        builder.ToTable("SeoTemplates");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.EntityType).IsRequired().HasMaxLength(50);
        builder.Property(t => t.TitlePattern).IsRequired().HasMaxLength(300);
        builder.Property(t => t.DescriptionPattern).IsRequired().HasMaxLength(1000);
        builder.Property(t => t.KeywordsPattern).HasMaxLength(500);
        builder.Property(t => t.OgImagePattern).HasMaxLength(1000);
        builder.Property(t => t.Language).IsRequired().HasMaxLength(10);

        builder.HasIndex(t => new { t.EntityType, t.Language }).IsUnique();
    }
}

public class SitemapEntryConfiguration : IEntityTypeConfiguration<SitemapEntry>
{
    public void Configure(EntityTypeBuilder<SitemapEntry> builder)
    {
        builder.ToTable("SitemapEntries");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Url).IsRequired().HasMaxLength(1000);
        builder.Property(s => s.Priority).HasPrecision(3, 2);
        builder.Property(s => s.ChangeFrequency).IsRequired().HasMaxLength(20);

        builder.HasIndex(s => s.Url).IsUnique();
        builder.HasIndex(s => s.IsActive);
    }
}

public class SeoMetadataConfiguration : IEntityTypeConfiguration<SeoMetadata>
{
    public void Configure(EntityTypeBuilder<SeoMetadata> builder)
    {
        builder.ToTable("SeoMetadata");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.RoutePattern).IsRequired().HasMaxLength(500);
        builder.Property(m => m.Title).IsRequired().HasMaxLength(300);
        builder.Property(m => m.Description).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.Keywords).HasMaxLength(500);
        builder.Property(m => m.OgTitle).HasMaxLength(300);
        builder.Property(m => m.OgDescription).HasMaxLength(1000);
        builder.Property(m => m.OgImage).HasMaxLength(1000);
        builder.Property(m => m.CanonicalUrl).HasMaxLength(500);
        builder.Property(m => m.Robots).IsRequired().HasMaxLength(50);
        builder.Property(m => m.Language).IsRequired().HasMaxLength(10);

        builder.HasIndex(m => new { m.RoutePattern, m.Language }).IsUnique();
    }
}
