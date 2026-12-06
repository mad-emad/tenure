using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Organization.Domain;

internal sealed class MilestoneConfiguration : IEntityTypeConfiguration<Milestone>
{
    public void Configure(EntityTypeBuilder<Milestone> builder)
    {
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Title).HasMaxLength(Milestone.TitleMaxLength);
        builder
            .Property(m => m.Description)
            .HasMaxLength(Milestone.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_milestones_year",
                $"year BETWEEN {Milestone.MinYear} AND {Milestone.MaxYear}"
            )
        );
        builder.HasIndex(m => new { m.OrganizationId, m.Year });
    }
}
