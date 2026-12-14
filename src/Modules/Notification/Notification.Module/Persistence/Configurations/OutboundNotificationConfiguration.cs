using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Notification.Module.Domain;

namespace Notification.Module.Persistence.Configurations;

internal sealed class OutboundNotificationConfiguration : IEntityTypeConfiguration<OutboundNotification>
{
    public void Configure(EntityTypeBuilder<OutboundNotification> builder)
    {
        builder.ToTable("OutboundNotifications");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedOnAdd();

        builder.Property(n => n.Channel).HasConversion<short>().IsRequired();
        builder.Property(n => n.Recipient).HasMaxLength(320).IsUnicode(false).IsRequired();
        builder.Property(n => n.TemplateKey).HasMaxLength(100).IsUnicode(false).IsRequired();
        builder.Property(n => n.SourceId).IsRequired();
        builder.Property(n => n.Payload).IsRequired();
        builder.Property(n => n.Status).HasConversion<short>().IsRequired();
        builder.Property(n => n.Attempts).IsRequired();
        builder.Property(n => n.NextAttemptAt).IsRequired();
        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.Error).HasMaxLength(OutboundNotification.MaxErrorLength);

        // A redelivered integration event must not create a second notification.
        builder
            .HasIndex(n => new
            {
                n.Channel,
                n.TemplateKey,
                n.SourceId,
            })
            .IsUnique();

        // Lets the dispatcher find due notifications without scanning the sent ones.
        builder.HasIndex(n => new { n.Status, n.NextAttemptAt });
    }
}
