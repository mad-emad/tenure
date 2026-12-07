using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements.Domain;

internal sealed class AnnouncementConfiguration : IEntityTypeConfiguration<Announcement>
{
    public void Configure(EntityTypeBuilder<Announcement> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Title).HasMaxLength(Announcement.TitleMaxLength);
        builder.Property(a => a.Body).HasMaxLength(Announcement.BodyMaxLength);
        builder
            .Property(a => a.AudienceScope)
            .HasDefaultValue(AudienceScope.Everyone)
            .HasSentinel(AudienceScope.Everyone);
        builder.PrimitiveCollection(a => a.AudienceIds).HasDefaultValueSql("'{}'");
        builder.HasOne<Employee>().WithMany().HasForeignKey(a => a.AuthorId);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_announcements_audience",
                "(audience_scope = 'Everyone') = (cardinality(audience_ids) = 0)"
            )
        );
        builder.HasIndex(a => new { a.OrganizationId, a.CreatedAt }).IsDescending(false, true);
    }
}
