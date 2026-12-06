using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Common.Activity;

internal sealed class AuditEventConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> builder)
    {
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.ActorName).HasMaxLength(AuditEvent.ActorNameMaxLength);
        builder.Property(e => e.Action).HasMaxLength(AuditEvent.ActionMaxLength);
        builder.Property(e => e.EntityType).HasMaxLength(AuditEvent.EntityTypeMaxLength);
        builder.Property(e => e.EntityLabel).HasMaxLength(AuditEvent.EntityLabelMaxLength);
        builder.Property(e => e.Changes).HasColumnType("jsonb");
        builder.Property(e => e.Note).HasMaxLength(AuditEvent.NoteMaxLength).HasDefaultValue("");

        builder
            .HasIndex(e => new
            {
                e.OrganizationId,
                e.EntityType,
                e.EntityId,
                e.OccurredAt,
            })
            .IsDescending(false, false, false, true)
            .HasDatabaseName("ix_audit_events_entity");
        builder.HasIndex(e => new { e.OrganizationId, e.OccurredAt }).IsDescending(false, true);
    }
}
