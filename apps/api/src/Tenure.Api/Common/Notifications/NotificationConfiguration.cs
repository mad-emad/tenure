using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Notifications;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.Property(n => n.Type).HasMaxLength(Notification.TypeMaxLength);
        builder.Property(n => n.EntityType).HasMaxLength(Notification.EntityTypeMaxLength);
        builder
            .Property(n => n.DisplayValues)
            .HasColumnType("jsonb")
            .HasDefaultValueSql("'{}'::jsonb");
        builder
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(n => n.RecipientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(n => new { n.RecipientId, n.CreatedAt }).IsDescending(false, true);
        builder
            .HasIndex(n => n.RecipientId)
            .HasFilter("read_at IS NULL")
            .HasDatabaseName("ix_notifications_recipient_id_unread");
    }
}
