using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class ShiftHolidaySetConfiguration : IEntityTypeConfiguration<ShiftHolidaySet>
{
    public void Configure(EntityTypeBuilder<ShiftHolidaySet> builder)
    {
        builder.HasKey(l => new { l.ShiftId, l.HolidaySetId });
        builder
            .HasOne<Shift>()
            .WithMany()
            .HasForeignKey(l => l.ShiftId)
            .OnDelete(DeleteBehavior.Cascade);
        // A holiday set linked to a shift cannot be deleted until it is unlinked.
        builder.HasOne<HolidaySet>().WithMany().HasForeignKey(l => l.HolidaySetId);
    }
}
