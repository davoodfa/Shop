using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Pricing;

namespace Shop.Infrastructure.Persistence.Configurations;

public class TaxRuleConfiguration : IEntityTypeConfiguration<TaxRule>
{
    public void Configure(EntityTypeBuilder<TaxRule> builder)
    {
        builder.ToTable("TaxRules");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.RatePercentage)
            .HasColumnType("decimal(5,2)")
            .IsRequired();

        builder.HasIndex(t => t.IsDefault);
        builder.HasIndex(t => t.IsActive);
    }
}

public class PriceRuleConfiguration : IEntityTypeConfiguration<PriceRule>
{
    public void Configure(EntityTypeBuilder<PriceRule> builder)
    {
        builder.ToTable("PriceRules");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(p => p.DiscountValue)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(p => p.SpecialPrice)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(p => p.ProductVariantId);
        builder.HasIndex(p => p.ProductId);
        builder.HasIndex(p => p.IsActive);
        builder.HasIndex(p => new { p.StartDateUtc, p.EndDateUtc });
    }
}
