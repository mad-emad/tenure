using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Domain;

internal sealed class JobOfferConfiguration : IEntityTypeConfiguration<JobOffer>
{
    public void Configure(EntityTypeBuilder<JobOffer> builder)
    {
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.JobTitle).HasMaxLength(JobOffer.JobTitleMaxLength);
        builder
            .Property(o => o.WorkType)
            .HasDefaultValue(WorkType.Permanent)
            .HasSentinel(WorkType.Permanent);
        builder
            .Property(o => o.TimeType)
            .HasDefaultValue(TimeType.FullTime)
            .HasSentinel(TimeType.FullTime);
        builder
            .Property(o => o.PaymentMethod)
            .HasDefaultValue(PaymentMethod.BankTransfer)
            .HasSentinel(PaymentMethod.BankTransfer);
        builder
            .Property(o => o.Status)
            .HasDefaultValue(JobOfferStatus.Draft)
            .HasSentinel(JobOfferStatus.Draft);
        builder
            .Property(o => o.ResponseNote)
            .HasMaxLength(JobOffer.ResponseNoteMaxLength)
            .HasDefaultValue("");
        builder
            .HasOne<Candidate>()
            .WithMany()
            .HasForeignKey(o => o.CandidateId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Company>().WithMany().HasForeignKey(o => o.CompanyId);
        builder.HasOne<Department>().WithMany().HasForeignKey(o => o.DepartmentId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_job_offers_basic_salary",
                "basic_salary IS NULL OR basic_salary >= 0"
            );
            t.HasCheckConstraint(
                "ck_job_offers_state",
                "(status = 'Draft' AND released_at IS NULL AND responded_at IS NULL) OR (status = 'Released' AND released_at IS NOT NULL AND responded_at IS NULL) OR (status IN ('Accepted','Rejected') AND released_at IS NOT NULL AND responded_at IS NOT NULL)"
            );
        });

        builder.HasIndex(o => o.CandidateId).IsUnique();
    }
}
