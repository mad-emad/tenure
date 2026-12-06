using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class AttendanceDayConfiguration : IEntityTypeConfiguration<AttendanceDay>
{
    public void Configure(EntityTypeBuilder<AttendanceDay> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.HasOne<Employee>().WithMany().HasForeignKey(d => d.EmployeeId);
        builder.HasIndex(d => new { d.EmployeeId, d.Date }).IsUnique();
        builder.HasIndex(d => new { d.OrganizationId, d.Date });
    }
}
