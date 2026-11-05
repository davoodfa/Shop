using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Reviews;

namespace Shop.Infrastructure.Persistence.Configurations;

public class ProductReviewConfiguration : IEntityTypeConfiguration<ProductReview>
{
    public void Configure(EntityTypeBuilder<ProductReview> builder)
    {
        builder.ToTable("ProductReviews");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.CustomerName).IsRequired().HasMaxLength(150);
        builder.Property(r => r.Title).HasMaxLength(200);
        builder.Property(r => r.Comment).IsRequired().HasMaxLength(2000);
        builder.Property(r => r.RejectionReason).HasMaxLength(500);
        builder.Property(r => r.ModeratedBy).HasMaxLength(150);

        builder.HasIndex(r => new { r.ProductId, r.Status });
        builder.HasIndex(r => new { r.CustomerId, r.ProductId });
    }
}
