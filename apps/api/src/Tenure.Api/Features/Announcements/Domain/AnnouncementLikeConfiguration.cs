using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements.Domain;

internal sealed class AnnouncementLikeConfiguration : IEntityTypeConfiguration<AnnouncementLike>
{
    public void Configure(EntityTypeBuilder<AnnouncementLike> builder)
    {
        builder.HasKey(l => new { l.AnnouncementId, l.EmployeeId });
        builder
            .HasOne<Announcement>()
            .WithMany()
            .HasForeignKey(l => l.AnnouncementId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
