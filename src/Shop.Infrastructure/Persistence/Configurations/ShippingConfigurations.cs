using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Shipping;

namespace Shop.Infrastructure.Persistence.Configurations;

public class ShippingMethodConfiguration : IEntityTypeConfiguration<ShippingMethod>
{
    public void Configure(EntityTypeBuilder<ShippingMethod> builder)
    {
        builder.ToTable("ShippingMethods");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Description)
            .HasMaxLength(500);

        builder.Property(s => s.Cost)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(s => s.FreeAboveSubtotal)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(s => s.IsActive);
    }
}

public class ShippingZoneConfiguration : IEntityTypeConfiguration<ShippingZone>
{
    public void Configure(EntityTypeBuilder<ShippingZone> builder)
    {
        builder.ToTable("ShippingZones");

        builder.HasKey(z => z.Id);
        builder.Property(z => z.Id).ValueGeneratedNever();

        builder.Property(z => z.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(z => z.Country)
            .HasMaxLength(100);

        builder.Property(z => z.StateOrProvince)
            .HasMaxLength(100);

        builder.Property(z => z.City)
            .HasMaxLength(100);

        builder.Property(z => z.PostalCodePattern)
            .HasMaxLength(50);

        builder.HasIndex(z => z.IsActive);

        builder.HasMany(z => z.Rates)
            .WithOne(r => r.ShippingZone)
            .HasForeignKey(r => r.ShippingZoneId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Navigation(z => z.Rates)
            .HasField("_rates")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ShippingRateConfiguration : IEntityTypeConfiguration<ShippingRate>
{
    public void Configure(EntityTypeBuilder<ShippingRate> builder)
    {
        builder.ToTable("ShippingRates");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.RateName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.BaseRate)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(r => r.PerKgRate)
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        builder.Property(r => r.MinWeightKg)
            .HasColumnType("decimal(18,2)");

        builder.Property(r => r.MaxWeightKg)
            .HasColumnType("decimal(18,2)");

        builder.Property(r => r.MinSubtotal)
            .HasColumnType("decimal(18,2)");

        builder.Property(r => r.FreeAboveSubtotal)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(r => r.ShippingMethodId);
        builder.HasIndex(r => r.ShippingZoneId);
        builder.HasIndex(r => r.IsActive);
    }
}

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(s => s.ShippingMethodName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Carrier)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.TrackingNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(s => s.TrackingNumber);

        builder.Property(s => s.TrackingUrl)
            .HasMaxLength(500);

        builder.Property(s => s.Notes)
            .HasMaxLength(1000);

        builder.HasIndex(s => s.OrderId);
        builder.HasIndex(s => s.Status);
        builder.HasIndex(s => s.CreatedAtUtc);

        builder.HasMany(s => s.Items)
            .WithOne(i => i.Shipment)
            .HasForeignKey(i => i.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(s => s.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class ShipmentItemConfiguration : IEntityTypeConfiguration<ShipmentItem>
{
    public void Configure(EntityTypeBuilder<ShipmentItem> builder)
    {
        builder.ToTable("ShipmentItems");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.Sku)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(i => i.ProductName)
            .IsRequired()
            .HasMaxLength(255);

        builder.HasIndex(i => i.ShipmentId);
        builder.HasIndex(i => i.OrderItemId);
    }
}
