using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Promotions;

namespace Shop.Infrastructure.Persistence.Configurations;

public class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.ToTable("Coupons");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(c => c.Code)
            .IsUnique();

        builder.Property(c => c.Description)
            .HasMaxLength(255);

        builder.Property(c => c.DiscountValue)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(c => c.MinOrderAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(c => c.MaxDiscountAmount)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(c => c.IsActive);
        builder.HasIndex(c => new { c.StartDateUtc, c.EndDateUtc });

        builder.HasMany(c => c.ApplicableProducts)
            .WithOne(p => p.Coupon)
            .HasForeignKey(p => p.CouponId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.ApplicableProducts)
            .HasField("_applicableProducts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(c => c.ApplicableCategories)
            .WithOne(cat => cat.Coupon)
            .HasForeignKey(cat => cat.CouponId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.ApplicableCategories)
            .HasField("_applicableCategories")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(c => c.Usages)
            .WithOne(u => u.Coupon)
            .HasForeignKey(u => u.CouponId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(c => c.Usages)
            .HasField("_usages")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class CouponUsageConfiguration : IEntityTypeConfiguration<CouponUsage>
{
    public void Configure(EntityTypeBuilder<CouponUsage> builder)
    {
        builder.ToTable("CouponUsages");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedNever();

        builder.Property(u => u.DiscountApplied)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(u => u.CouponId);
        builder.HasIndex(u => u.CustomerId);
        builder.HasIndex(u => u.OrderId);
        builder.HasIndex(u => u.UsedAtUtc);
    }
}

public class CouponProductConfiguration : IEntityTypeConfiguration<CouponProduct>
{
    public void Configure(EntityTypeBuilder<CouponProduct> builder)
    {
        builder.ToTable("CouponProducts");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.HasIndex(p => new { p.CouponId, p.ProductId })
            .IsUnique();
    }
}

public class CouponCategoryConfiguration : IEntityTypeConfiguration<CouponCategory>
{
    public void Configure(EntityTypeBuilder<CouponCategory> builder)
    {
        builder.ToTable("CouponCategories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.HasIndex(c => new { c.CouponId, c.CategoryId })
            .IsUnique();
    }
}

public class PromotionCampaignConfiguration : IEntityTypeConfiguration<PromotionCampaign>
{
    public void Configure(EntityTypeBuilder<PromotionCampaign> builder)
    {
        builder.ToTable("PromotionCampaigns");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.Description)
            .HasMaxLength(500);

        builder.Property(p => p.DiscountValue)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(p => p.MinOrderAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(p => p.MaxDiscountAmount)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(p => p.IsActive);
        builder.HasIndex(p => p.Priority);
        builder.HasIndex(p => new { p.StartDateUtc, p.EndDateUtc });
    }
}
