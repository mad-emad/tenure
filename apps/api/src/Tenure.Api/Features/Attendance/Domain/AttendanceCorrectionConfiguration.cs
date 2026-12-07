using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class AttendanceCorrectionConfiguration
    : IEntityTypeConfiguration<AttendanceCorrection>
{
    public void Configure(EntityTypeBuilder<AttendanceCorrection> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Reason).HasMaxLength(AttendanceCorrection.ReasonMaxLength);
        builder
            .Property(c => c.Status)
            .HasDefaultValue(AttendanceCorrectionStatus.Waiting)
            .HasSentinel(AttendanceCorrectionStatus.Waiting);
        builder
            .Property(c => c.DecisionNote)
            .HasMaxLength(AttendanceCorrection.DecisionNoteMaxLength)
            .HasDefaultValue("");
        builder.HasOne<Employee>().WithMany().HasForeignKey(c => c.EmployeeId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_attendance_corrections_order",
                "proposed_check_in < proposed_check_out"
            );
            t.HasCheckConstraint(
                "ck_attendance_corrections_decision",
                "(status IN ('Approved','Rejected')) = (decided_at IS NOT NULL)"
            );
        });

        builder
            .HasIndex(c => new { c.EmployeeId, c.Date })
            .IsUnique()
            .HasFilter("status = 'Waiting'")
            .HasDatabaseName("ux_attendance_corrections_employee_id_date_waiting");
        // The filtered index above would replace the foreign-key index (DM-13).
        builder.HasIndex(c => c.EmployeeId, "ix_attendance_corrections_employee_id");
        builder.HasIndex(c => new { c.OrganizationId, c.Status });
    }
}
