using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.People.Domain;

internal sealed class CommentMentionConfiguration : IEntityTypeConfiguration<CommentMention>
{
    public void Configure(EntityTypeBuilder<CommentMention> builder)
    {
        builder.HasKey(m => new { m.CommentId, m.EmployeeId });
        builder
            .HasOne<Comment>()
            .WithMany()
            .HasForeignKey(m => m.CommentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(m => m.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
