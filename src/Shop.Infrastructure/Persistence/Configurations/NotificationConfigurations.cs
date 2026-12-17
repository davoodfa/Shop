using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shop.Domain.Modules.Notifications;

namespace Shop.Infrastructure.Persistence.Configurations;

public class NotificationTemplateConfiguration : IEntityTypeConfiguration<NotificationTemplate>
{
    public void Configure(EntityTypeBuilder<NotificationTemplate> builder)
    {
        builder.ToTable("NotificationTemplates");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Type).IsRequired().HasMaxLength(100);
        builder.Property(t => t.SubjectTemplate).HasMaxLength(300);
        builder.Property(t => t.BodyTemplate).IsRequired();
        builder.Property(t => t.Language).IsRequired().HasMaxLength(10);
        builder.Property(t => t.Provider).HasMaxLength(50);
        builder.Property(t => t.Description).HasMaxLength(300);
        builder.Property(t => t.ExpectedParameters).HasMaxLength(300);
        builder.Property(t => t.SendType).HasMaxLength(50);

        builder.HasIndex(t => new { t.Type, t.Channel, t.Language }).IsUnique();
    }
}

public class NotificationLogConfiguration : IEntityTypeConfiguration<NotificationLog>
{
    public void Configure(EntityTypeBuilder<NotificationLog> builder)
    {
        builder.ToTable("NotificationLogs");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        builder.Property(l => l.Recipient).IsRequired().HasMaxLength(250);
        builder.Property(l => l.NotificationType).IsRequired().HasMaxLength(100);
        builder.Property(l => l.Subject).HasMaxLength(300);
        builder.Property(l => l.Content).IsRequired();
        builder.Property(l => l.ErrorMessage).HasMaxLength(1000);
        builder.Property(l => l.Provider).HasMaxLength(50);
        builder.Property(l => l.MessageId).HasMaxLength(100);
        builder.Property(l => l.IdempotencyKey).HasMaxLength(100);
        builder.Property(l => l.Cost).HasPrecision(18, 2);

        builder.HasIndex(l => l.SentAtUtc);
        builder.HasIndex(l => l.Recipient);
        builder.HasIndex(l => l.Status);
        builder.HasIndex(l => l.OrderId);
        builder.HasIndex(l => l.IdempotencyKey);
    }
}

public class SmsConfigurationConfiguration : IEntityTypeConfiguration<SmsConfiguration>
{
    public void Configure(EntityTypeBuilder<SmsConfiguration> builder)
    {
        builder.ToTable("SmsConfigurations");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.ProviderName).IsRequired().HasMaxLength(50);
        builder.Property(c => c.ApiKey).HasMaxLength(500);
        builder.Property(c => c.LineNumber).HasMaxLength(50);
        builder.Property(c => c.BaseUrl).IsRequired().HasMaxLength(250);
        builder.Property(c => c.LastTestMessage).HasMaxLength(500);
        builder.Property(c => c.LastSentStatus).HasMaxLength(100);
        builder.Property(c => c.CreatedBy).HasMaxLength(150);
        builder.Property(c => c.LastModifiedBy).HasMaxLength(150);
    }
}
