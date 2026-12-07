using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> builder)
    {
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder
            .Property(s => s.Name)
            .HasMaxLength(Shift.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(s => s.Description)
            .HasMaxLength(Shift.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.Property(s => s.Color).HasDefaultValue(TagColor.Blue).HasSentinel(TagColor.Blue);
        builder.Property(s => s.ShortfallAllowanceMinutes).HasDefaultValue(0);
        builder.PrimitiveCollection(s => s.WorkingDays).HasDefaultValueSql("'{1,2,3,4,5}'");

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_shifts_times_differ", "start_time <> end_time");
            t.HasCheckConstraint(
                "ck_shifts_thresholds",
                $"half_day_minutes > 0 AND half_day_minutes <= full_day_minutes AND full_day_minutes <= {Shift.MinutesPerDay}"
            );
            t.HasCheckConstraint(
                "ck_shifts_shortfall_allowance",
                $"shortfall_allowance_minutes BETWEEN 0 AND {Shift.MaxShortfallAllowanceMinutes} AND shortfall_allowance_minutes < full_day_minutes"
            );
            t.HasCheckConstraint(
                "ck_shifts_working_days",
                "cardinality(working_days) >= 1 AND working_days <@ '{0,1,2,3,4,5,6}'"
            );
        });

        builder.HasIndex(s => new { s.OrganizationId, s.Name }).IsUnique();
    }
}
