using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.Property(h => h.Id).ValueGeneratedNever();
        builder.Property(h => h.Name).HasMaxLength(Holiday.NameMaxLength);
        builder
            .HasOne<HolidaySet>()
            .WithMany()
            .HasForeignKey(h => h.HolidaySetId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(h => new { h.HolidaySetId, h.Date }).IsUnique();
    }
}
