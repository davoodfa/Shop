using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Payments;

namespace Shop.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.Amount)
            .HasColumnType("decimal(18,2)");

        builder.Property(p => p.AmountRefunded)
            .HasColumnType("decimal(18,2)");

        builder.Property(p => p.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(p => p.ProviderName)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(p => p.TrackingNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(p => p.TrackingNumber)
            .IsUnique();

        builder.Property(p => p.ReferenceNumber)
            .HasMaxLength(150);

        builder.Property(p => p.AuthorityToken)
            .HasMaxLength(255);

        builder.HasIndex(p => p.AuthorityToken);

        builder.Property(p => p.MaskedCardNumber)
            .HasMaxLength(30);

        builder.Property(p => p.CardHolderName)
            .HasMaxLength(150);

        builder.Property(p => p.FailureReason)
            .HasMaxLength(1000);

        builder.HasIndex(p => p.OrderId);
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => p.CreatedAtUtc);

        builder.HasMany(p => p.Attempts)
            .WithOne(a => a.Payment)
            .HasForeignKey(a => a.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Attempts)
            .HasField("_attempts")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.Transactions)
            .WithOne(t => t.Payment)
            .HasForeignKey(t => t.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Transactions)
            .HasField("_transactions")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class PaymentAttemptConfiguration : IEntityTypeConfiguration<PaymentAttempt>
{
    public void Configure(EntityTypeBuilder<PaymentAttempt> builder)
    {
        builder.ToTable("PaymentAttempts");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.ProviderName)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(a => a.Authority)
            .HasMaxLength(255);

        builder.Property(a => a.RedirectUrl)
            .HasMaxLength(2000);

        builder.Property(a => a.Amount)
            .HasColumnType("decimal(18,2)");

        builder.Property(a => a.FailureReason)
            .HasMaxLength(1000);

        builder.HasIndex(a => a.PaymentId);
        builder.HasIndex(a => a.Authority);
    }
}

public class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Amount)
            .HasColumnType("decimal(18,2)");

        builder.Property(t => t.ProviderTransactionId)
            .HasMaxLength(150);

        builder.Property(t => t.ReferenceNumber)
            .HasMaxLength(150);

        builder.Property(t => t.ErrorMessage)
            .HasMaxLength(1000);

        builder.HasIndex(t => t.PaymentId);
        builder.HasIndex(t => t.ReferenceNumber);
        builder.HasIndex(t => t.CreatedAtUtc);
    }
}

public class PaymentGatewayConfiguration : IEntityTypeConfiguration<PaymentGateway>
{
    public void Configure(EntityTypeBuilder<PaymentGateway> builder)
    {
        builder.ToTable("PaymentGateways");

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();

        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(g => g.Name)
            .IsUnique();

        builder.Property(g => g.DisplayName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(g => g.Description)
            .HasMaxLength(500);

        builder.Property(g => g.ProviderType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(g => g.MerchantId)
            .HasMaxLength(255);

        builder.Property(g => g.ApiKey)
            .HasMaxLength(255);

        builder.Property(g => g.TerminalId)
            .HasMaxLength(100);

        builder.Property(g => g.Username)
            .HasMaxLength(100);

        builder.Property(g => g.Password)
            .HasMaxLength(255);

        builder.Property(g => g.BaseUrl)
            .HasMaxLength(500);

        builder.Property(g => g.AdditionalSettingsJson)
            .HasMaxLength(4000);

        builder.HasIndex(g => g.IsActive);
        builder.HasIndex(g => g.DisplayOrder);
    }
}
