using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Inventory;

namespace Shop.Infrastructure.Persistence.Configurations;

public class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> builder)
    {
        builder.ToTable("Warehouses");

        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).ValueGeneratedNever();

        builder.Property(w => w.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(w => w.Code)
            .IsUnique();

        builder.Property(w => w.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(w => w.Address)
            .HasMaxLength(500);

        builder.HasIndex(w => w.IsDefault);
        builder.HasIndex(w => w.IsActive);
    }
}

public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
{
    public void Configure(EntityTypeBuilder<StockItem> builder)
    {
        builder.ToTable("StockItems");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Sku)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(s => new { s.ProductVariantId, s.WarehouseId })
            .IsUnique();

        builder.HasIndex(s => s.Sku);

        builder.Property(s => s.RowVersion)
            .IsRowVersion();

        builder.HasOne(s => s.Warehouse)
            .WithMany()
            .HasForeignKey(s => s.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("StockReservations");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.ReferenceId)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.ReferenceType)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(r => new { r.ProductVariantId, r.Status });
        builder.HasIndex(r => new { r.ReferenceType, r.ReferenceId });
        builder.HasIndex(r => r.ExpiresAtUtc);
    }
}

public class StockLedgerEntryConfiguration : IEntityTypeConfiguration<StockLedgerEntry>
{
    public void Configure(EntityTypeBuilder<StockLedgerEntry> builder)
    {
        builder.ToTable("StockLedgerEntries");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.Sku)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(l => l.Reason)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(l => l.ReferenceType)
            .HasMaxLength(50);

        builder.Property(l => l.ReferenceId)
            .HasMaxLength(100);

        builder.Property(l => l.UserId)
            .HasMaxLength(100);

        builder.HasIndex(l => l.StockItemId);
        builder.HasIndex(l => l.ProductVariantId);
        builder.HasIndex(l => l.WarehouseId);
        builder.HasIndex(l => l.CreatedAtUtc);
    }
}

public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.ReferenceNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(m => m.Notes)
            .HasMaxLength(500);

        builder.HasIndex(m => m.ReferenceNumber)
            .IsUnique();

        builder.HasIndex(m => m.Status);
    }
}
