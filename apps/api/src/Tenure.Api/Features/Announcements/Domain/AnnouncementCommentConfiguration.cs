using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Announcements.Domain;

internal sealed class AnnouncementCommentConfiguration
    : IEntityTypeConfiguration<AnnouncementComment>
{
    public void Configure(EntityTypeBuilder<AnnouncementComment> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Body).HasMaxLength(AnnouncementComment.BodyMaxLength);
        builder
            .HasOne<Announcement>()
            .WithMany()
            .HasForeignKey(c => c.AnnouncementId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<AnnouncementComment>()
            .WithMany()
            .HasForeignKey(c => c.ParentCommentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(c => c.AuthorId);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_announcement_comments_parent_not_self",
                "parent_comment_id <> id"
            )
        );
    }
}
