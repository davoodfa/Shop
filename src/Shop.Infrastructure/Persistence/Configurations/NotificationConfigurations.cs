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

        builder.HasIndex(l => l.SentAtUtc);
    }
}
