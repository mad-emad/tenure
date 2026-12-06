using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class HolidaySetConfiguration : IEntityTypeConfiguration<HolidaySet>
{
    public void Configure(EntityTypeBuilder<HolidaySet> builder)
    {
        builder.Property(h => h.Id).ValueGeneratedNever();
        builder
            .Property(h => h.Name)
            .HasMaxLength(HolidaySet.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(h => h.Description)
            .HasMaxLength(HolidaySet.DescriptionMaxLength)
            .HasDefaultValue("");
        builder
            .Property(h => h.PayMultiplier)
            .HasPrecision(4, 2)
            .HasDefaultValue(HolidaySet.MinPayMultiplier)
            .HasSentinel(HolidaySet.MinPayMultiplier);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_holiday_sets_pay_multiplier",
                "pay_multiplier BETWEEN 1 AND 10"
            )
        );
        builder.HasIndex(h => new { h.OrganizationId, h.Name }).IsUnique();
    }
}
