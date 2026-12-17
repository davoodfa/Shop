using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Cms;

namespace Shop.Infrastructure.Persistence.Configurations;

public class CmsPageConfiguration : IEntityTypeConfiguration<CmsPage>
{
    public void Configure(EntityTypeBuilder<CmsPage> builder)
    {
        builder.ToTable("CmsPages");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Slug).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Title).IsRequired().HasMaxLength(300);
        builder.Property(p => p.Language).IsRequired().HasMaxLength(10);
        builder.Property(p => p.Content).IsRequired();
        builder.Property(p => p.MetaTitle).HasMaxLength(300);
        builder.Property(p => p.MetaDescription).HasMaxLength(1000);
        builder.Property(p => p.CanonicalUrl).HasMaxLength(500);

        builder.HasIndex(p => new { p.Slug, p.Language }).IsUnique();
    }
}

public class BannerConfiguration : IEntityTypeConfiguration<Banner>
{
    public void Configure(EntityTypeBuilder<Banner> builder)
    {
        builder.ToTable("Banners");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();

        builder.Property(b => b.Title).IsRequired().HasMaxLength(250);
        builder.Property(b => b.Subtitle).HasMaxLength(500);
        builder.Property(b => b.ImageUrl).IsRequired().HasMaxLength(1000);
        builder.Property(b => b.LinkUrl).HasMaxLength(1000);
        builder.Property(b => b.Slot).IsRequired().HasMaxLength(50);
        builder.Property(b => b.Language).IsRequired().HasMaxLength(10);

        builder.HasIndex(b => new { b.Slot, b.Language, b.IsActive, b.DisplayOrder });
    }
}

public class MenuConfiguration : IEntityTypeConfiguration<Menu>
{
    public void Configure(EntityTypeBuilder<Menu> builder)
    {
        builder.ToTable("Menus");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.Code).IsRequired().HasMaxLength(100);
        builder.Property(m => m.Title).IsRequired().HasMaxLength(200);
        builder.Property(m => m.Language).IsRequired().HasMaxLength(10);

        builder.HasIndex(m => new { m.Code, m.Language }).IsUnique();

        builder.HasMany(m => m.Items)
            .WithOne(i => i.Menu)
            .HasForeignKey(i => i.MenuId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(m => m.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.Title).IsRequired().HasMaxLength(200);
        builder.Property(i => i.Url).IsRequired().HasMaxLength(1000);
        builder.Property(i => i.Icon).HasMaxLength(100);
        builder.Property(i => i.Target).IsRequired().HasMaxLength(20);

        builder.HasOne(i => i.Parent)
            .WithMany(i => i.Children)
            .HasForeignKey(i => i.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(i => i.Children)
            .HasField("_children")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class HomeSectionConfiguration : IEntityTypeConfiguration<HomeSection>
{
    public void Configure(EntityTypeBuilder<HomeSection> builder)
    {
        builder.ToTable("HomeSections");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.SectionType).IsRequired().HasMaxLength(50);
        builder.Property(s => s.Title).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Subtitle).HasMaxLength(500);
        builder.Property(s => s.ConfigJson).IsRequired();
        builder.Property(s => s.Language).IsRequired().HasMaxLength(10);

        builder.HasIndex(s => new { s.Language, s.IsActive, s.DisplayOrder });
    }
}

public class LandingPageConfiguration : IEntityTypeConfiguration<LandingPage>
{
    public void Configure(EntityTypeBuilder<LandingPage> builder)
    {
        builder.ToTable("LandingPages");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.Slug).IsRequired().HasMaxLength(200);
        builder.Property(l => l.Title).IsRequired().HasMaxLength(300);
        builder.Property(l => l.Language).IsRequired().HasMaxLength(10);
        builder.Property(l => l.HeroTitle).HasMaxLength(300);
        builder.Property(l => l.HeroSubtitle).HasMaxLength(500);
        builder.Property(l => l.HeroImageUrl).HasMaxLength(1000);
        builder.Property(l => l.CtaText).HasMaxLength(100);
        builder.Property(l => l.CtaUrl).HasMaxLength(1000);
        builder.Property(l => l.MetaTitle).HasMaxLength(300);
        builder.Property(l => l.MetaDescription).HasMaxLength(1000);
        builder.Property(l => l.CanonicalUrl).HasMaxLength(500);

        builder.HasIndex(l => new { l.Slug, l.Language }).IsUnique();
    }
}

public class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.ToTable("Articles");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.Title).IsRequired().HasMaxLength(400);
        builder.Property(a => a.Slug).IsRequired().HasMaxLength(300);
        builder.Property(a => a.Summary).HasMaxLength(1500);
        builder.Property(a => a.Content).IsRequired();
        builder.Property(a => a.FeaturedImageUrl).HasMaxLength(1000);
        builder.Property(a => a.ImageAlt).HasMaxLength(400);
        builder.Property(a => a.Category).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Tags).HasMaxLength(500);
        builder.Property(a => a.Author).IsRequired().HasMaxLength(150);
        builder.Property(a => a.Language).IsRequired().HasMaxLength(10);
        builder.Property(a => a.MetaTitle).HasMaxLength(300);
        builder.Property(a => a.MetaDescription).HasMaxLength(1000);
        builder.Property(a => a.CanonicalUrl).HasMaxLength(500);

        builder.HasIndex(a => new { a.Slug, a.Language }).IsUnique();
        builder.HasIndex(a => new { a.Status, a.Language, a.PublishedAtUtc });
        builder.HasIndex(a => new { a.Category, a.Language });
    }
}

public class MediaAssetConfiguration : IEntityTypeConfiguration<MediaAsset>
{
    public void Configure(EntityTypeBuilder<MediaAsset> builder)
    {
        builder.ToTable("MediaAssets");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.FileName).IsRequired().HasMaxLength(300);
        builder.Property(m => m.StorageFileName).IsRequired().HasMaxLength(300);
        builder.Property(m => m.FileUrl).IsRequired().HasMaxLength(1000);
        builder.Property(m => m.ContentType).IsRequired().HasMaxLength(100);
        builder.Property(m => m.Title).HasMaxLength(300);
        builder.Property(m => m.AltText).HasMaxLength(500);
        builder.Property(m => m.Folder).IsRequired().HasMaxLength(100);

        builder.HasIndex(m => m.FileUrl).IsUnique();
        builder.HasIndex(m => new { m.Folder, m.CreatedAtUtc });
    }
}
