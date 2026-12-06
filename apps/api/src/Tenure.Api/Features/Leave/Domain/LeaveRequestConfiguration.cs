using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Domain;

internal sealed class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder
            .Property(r => r.Reason)
            .HasMaxLength(LeaveRequest.ReasonMaxLength)
            .HasDefaultValue("");
        builder
            .Property(r => r.Status)
            .HasDefaultValue(LeaveRequestStatus.Waiting)
            .HasSentinel(LeaveRequestStatus.Waiting);
        builder
            .Property(r => r.DecisionNote)
            .HasMaxLength(LeaveRequest.DecisionNoteMaxLength)
            .HasDefaultValue("");
        builder.HasOne<Employee>().WithMany().HasForeignKey(r => r.EmployeeId);
        builder.HasOne<LeavePolicy>().WithMany().HasForeignKey(r => r.LeavePolicyId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_leave_requests_range",
                $"start_date <= end_date AND end_date - start_date <= {LeaveRequest.MaxRangeDays}"
            );
            t.HasCheckConstraint(
                "ck_leave_requests_state",
                "(status = 'Waiting' AND decided_at IS NULL AND cancelled_at IS NULL) OR (status IN ('Approved','Rejected') AND decided_at IS NOT NULL AND cancelled_at IS NULL) OR (status = 'Cancelled' AND cancelled_at IS NOT NULL)"
            );
        });

        // The target of the days' composite foreign key, so a day's person is its requester (DM-83).
        builder
            .HasAlternateKey(r => new { r.Id, r.EmployeeId })
            .HasName("ux_leave_requests_id_employee_id");
        builder.HasIndex(r => new { r.OrganizationId, r.Status });
    }
}
