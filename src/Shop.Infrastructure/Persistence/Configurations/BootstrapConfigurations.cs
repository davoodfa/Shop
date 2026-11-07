using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Bootstrap;

namespace Shop.Infrastructure.Persistence.Configurations;

public class StoreBootstrapStateConfiguration : IEntityTypeConfiguration<StoreBootstrapState>
{
    public void Configure(EntityTypeBuilder<StoreBootstrapState> builder)
    {
        builder.ToTable("StoreBootstrapStates");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SeedVersion).HasMaxLength(32);
        builder.Property(s => s.PurgedBy).HasMaxLength(128);
        builder.Property(s => s.CompletedStepsJson).HasMaxLength(1024);
        builder.Property(s => s.StoreSettingsJson).HasColumnType("nvarchar(max)");
        builder.Property(s => s.CreatedBy).HasMaxLength(128);
        builder.Property(s => s.LastModifiedBy).HasMaxLength(128);
    }
}

public class SeedBatchConfiguration : IEntityTypeConfiguration<SeedBatch>
{
    public void Configure(EntityTypeBuilder<SeedBatch> builder)
    {
        builder.ToTable("SeedBatches");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.SeedVersion).HasMaxLength(32).IsRequired();
        builder.Property(b => b.BatchName).HasMaxLength(128).IsRequired();
        builder.Property(b => b.PurgedBy).HasMaxLength(128);
        builder.Property(b => b.MetadataJson).HasColumnType("nvarchar(max)");
        builder.Property(b => b.CreatedBy).HasMaxLength(128);
        builder.Property(b => b.LastModifiedBy).HasMaxLength(128);
    }
}
