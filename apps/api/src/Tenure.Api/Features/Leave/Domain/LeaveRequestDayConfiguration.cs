using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Leave.Domain;

internal sealed class LeaveRequestDayConfiguration : IEntityTypeConfiguration<LeaveRequestDay>
{
    public void Configure(EntityTypeBuilder<LeaveRequestDay> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.IsActive).HasDefaultValue(true).HasSentinel(true);
        builder
            .HasOne<LeaveRequest>()
            .WithMany()
            .HasForeignKey(d => new { d.LeaveRequestId, d.EmployeeId })
            .HasPrincipalKey(r => new { r.Id, r.EmployeeId })
            .OnDelete(DeleteBehavior.Cascade);

        // No half day is held by two live requests (DM-85).
        builder
            .HasIndex(d => new
            {
                d.EmployeeId,
                d.Date,
                d.Half,
            })
            .IsUnique()
            .HasFilter("is_active")
            .HasDatabaseName("ux_leave_request_days_employee_id_date_half_active");
        builder
            .HasIndex(d => new
            {
                d.LeaveRequestId,
                d.Date,
                d.Half,
            })
            .IsUnique();
        builder
            .HasIndex(d => new { d.OrganizationId, d.Date })
            .HasFilter("is_active")
            .HasDatabaseName("ix_leave_request_days_organization_id_date");
        // The filtered index above would replace the foreign-key index; the cascade needs it (DM-13).
        builder.HasIndex(d => d.OrganizationId, "ix_leave_request_days_organization_id");
    }
}
