using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements.Domain;

internal sealed class AnnouncementCommentLikeConfiguration
    : IEntityTypeConfiguration<AnnouncementCommentLike>
{
    public void Configure(EntityTypeBuilder<AnnouncementCommentLike> builder)
    {
        builder.HasKey(l => new { l.AnnouncementCommentId, l.EmployeeId });
        builder
            .HasOne<AnnouncementComment>()
            .WithMany()
            .HasForeignKey(l => l.AnnouncementCommentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
