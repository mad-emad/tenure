using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class AttendancePunchConfiguration : IEntityTypeConfiguration<AttendancePunch>
{
    public void Configure(EntityTypeBuilder<AttendancePunch> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder
            .HasOne<AttendanceDay>()
            .WithMany()
            .HasForeignKey(p => p.AttendanceDayId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => new { p.AttendanceDayId, p.OccurredAt }).IsUnique();
    }
}
