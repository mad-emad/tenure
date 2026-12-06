using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.People.Domain;

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Body).HasMaxLength(Comment.BodyMaxLength);
        builder
            .HasOne<Company>()
            .WithMany()
            .HasForeignKey(c => c.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(c => c.EmployeeId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(c => c.AuthorId);
        builder.ToTable(t =>
            t.HasCheckConstraint(
                "ck_comments_one_target",
                "num_nonnulls(company_id, employee_id) = 1"
            )
        );
    }
}
