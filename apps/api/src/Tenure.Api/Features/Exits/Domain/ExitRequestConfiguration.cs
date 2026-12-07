using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits.Domain;

internal sealed class ExitRequestConfiguration : IEntityTypeConfiguration<ExitRequest>
{
    public void Configure(EntityTypeBuilder<ExitRequest> builder)
    {
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Reason).HasMaxLength(ExitRequest.ReasonMaxLength);
        builder.Property(r => r.DiscussedWithEmployee).HasDefaultValue(false);
        builder
            .Property(r => r.Status)
            .HasDefaultValue(ExitRequestStatus.Waiting)
            .HasSentinel(ExitRequestStatus.Waiting);
        builder
            .Property(r => r.DecisionNote)
            .HasMaxLength(ExitRequest.DecisionNoteMaxLength)
            .HasDefaultValue("");
        builder.HasOne<Employee>().WithMany().HasForeignKey(r => r.EmployeeId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(r => r.FiledById);

        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_exit_requests_decision",
                "(status IN ('Approved','Rejected')) = (decided_at IS NOT NULL)"
            )
        );

        // At most one waiting exit per person.
        builder
            .HasIndex(r => r.EmployeeId)
            .IsUnique()
            .HasFilter("status = 'Waiting'")
            .HasDatabaseName("ux_exit_requests_employee_id_waiting");
        // The filtered index above would replace the foreign-key index (DM-13).
        builder.HasIndex(r => r.EmployeeId, "ix_exit_requests_employee_id");
        builder.HasIndex(r => new { r.OrganizationId, r.Status });
    }
}
