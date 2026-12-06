using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Domain;

internal sealed class CandidateTaskConfiguration : IEntityTypeConfiguration<CandidateTask>
{
    public void Configure(EntityTypeBuilder<CandidateTask> builder)
    {
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Name).HasMaxLength(CandidateTask.NameMaxLength);
        builder
            .Property(t => t.Description)
            .HasMaxLength(CandidateTask.DescriptionMaxLength)
            .HasDefaultValue("");
        builder
            .Property(t => t.Status)
            .HasDefaultValue(CandidateTaskStatus.NotStarted)
            .HasSentinel(CandidateTaskStatus.NotStarted);
        builder
            .Property(t => t.Feedback)
            .HasMaxLength(CandidateTask.FeedbackMaxLength)
            .HasDefaultValue("");
        builder
            .HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(t => t.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(t => t.FeedbackProviderId);
        builder.ToTable(t =>
            t.HasCheckConstraint("ck_candidate_tasks_dates", "ends_on >= starts_on")
        );
    }
}
