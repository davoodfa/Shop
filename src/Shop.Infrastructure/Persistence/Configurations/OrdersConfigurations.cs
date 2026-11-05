using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Orders;

namespace Shop.Infrastructure.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(o => o.OrderNumber)
            .IsUnique();

        builder.Property(o => o.CustomerEmail)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(o => o.CustomerPhone)
            .HasMaxLength(50);

        builder.Property(o => o.ShippingMethodName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(o => o.ShippingFee)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.Subtotal)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.DiscountAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.CouponCode)
            .HasMaxLength(50);

        builder.Property(o => o.TaxAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.TotalAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(o => o.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(o => o.IdempotencyKey)
            .HasMaxLength(100);

        builder.HasIndex(o => o.IdempotencyKey)
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL");

        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.CreatedAtUtc);

        // Owns ShippingAddress (OrderAddressSnapshot)
        builder.OwnsOne(o => o.ShippingAddress, a =>
        {
            a.Property(p => p.FullName).HasColumnName("ShippingFullName").HasMaxLength(150).IsRequired();
            a.Property(p => p.StreetLine1).HasColumnName("ShippingStreetLine1").HasMaxLength(255).IsRequired();
            a.Property(p => p.StreetLine2).HasColumnName("ShippingStreetLine2").HasMaxLength(255);
            a.Property(p => p.City).HasColumnName("ShippingCity").HasMaxLength(100).IsRequired();
            a.Property(p => p.StateOrProvince).HasColumnName("ShippingStateOrProvince").HasMaxLength(100);
            a.Property(p => p.PostalCode).HasColumnName("ShippingPostalCode").HasMaxLength(50).IsRequired();
            a.Property(p => p.Country).HasColumnName("ShippingCountry").HasMaxLength(100).IsRequired();
            a.Property(p => p.PhoneNumber).HasColumnName("ShippingPhoneNumber").HasMaxLength(50).IsRequired();
        });

        // Owns BillingAddress (OrderAddressSnapshot)
        builder.OwnsOne(o => o.BillingAddress, a =>
        {
            a.Property(p => p.FullName).HasColumnName("BillingFullName").HasMaxLength(150);
            a.Property(p => p.StreetLine1).HasColumnName("BillingStreetLine1").HasMaxLength(255);
            a.Property(p => p.StreetLine2).HasColumnName("BillingStreetLine2").HasMaxLength(255);
            a.Property(p => p.City).HasColumnName("BillingCity").HasMaxLength(100);
            a.Property(p => p.StateOrProvince).HasColumnName("BillingStateOrProvince").HasMaxLength(100);
            a.Property(p => p.PostalCode).HasColumnName("BillingPostalCode").HasMaxLength(50);
            a.Property(p => p.Country).HasColumnName("BillingCountry").HasMaxLength(100);
            a.Property(p => p.PhoneNumber).HasColumnName("BillingPhoneNumber").HasMaxLength(50);
        });

        // Owns OrderCancellation
        builder.OwnsOne(o => o.Cancellation, c =>
        {
            c.Property(p => p.Reason).HasColumnName("CancellationReason").HasMaxLength(500);
            c.Property(p => p.CancelledAtUtc).HasColumnName("CancelledAtUtc");
            c.Property(p => p.CancelledBy).HasColumnName("CancelledBy").HasMaxLength(100);
            c.Property(p => p.RefundRequired).HasColumnName("CancellationRefundRequired");
        });

        builder.HasMany(o => o.Items)
            .WithOne(i => i.Order)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(o => o.StatusHistory)
            .WithOne(h => h.Order)
            .HasForeignKey(h => h.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.StatusHistory)
            .HasField("_statusHistory")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(o => o.OrderNotes)
            .WithOne(n => n.Order)
            .HasForeignKey(n => n.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.OrderNotes)
            .HasField("_notes")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.ProductName)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(i => i.VariantSku)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(i => i.UnitPrice)
            .HasColumnType("decimal(18,2)");

        builder.Property(i => i.DiscountAmount)
            .HasColumnType("decimal(18,2)");

        builder.Property(i => i.TotalPrice)
            .HasColumnType("decimal(18,2)");

        builder.HasIndex(i => i.ProductVariantId);
        builder.HasIndex(i => i.ProductId);
    }
}

public class OrderStatusHistoryConfiguration : IEntityTypeConfiguration<OrderStatusHistory>
{
    public void Configure(EntityTypeBuilder<OrderStatusHistory> builder)
    {
        builder.ToTable("OrderStatusHistories");

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).ValueGeneratedNever();

        builder.Property(h => h.Comment)
            .HasMaxLength(500);

        builder.Property(h => h.CreatedBy)
            .HasMaxLength(100);

        builder.HasIndex(h => h.OrderId);
        builder.HasIndex(h => h.CreatedAtUtc);
    }
}

public class OrderNoteConfiguration : IEntityTypeConfiguration<OrderNote>
{
    public void Configure(EntityTypeBuilder<OrderNote> builder)
    {
        builder.ToTable("OrderNotes");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();

        builder.Property(n => n.Note)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(n => n.CreatedBy)
            .HasMaxLength(100);

        builder.HasIndex(n => n.OrderId);
        builder.HasIndex(n => n.CreatedAtUtc);
    }
}
