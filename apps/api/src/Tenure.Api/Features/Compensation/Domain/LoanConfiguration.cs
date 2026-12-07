using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.Domain;

internal sealed class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Reason).HasMaxLength(Loan.ReasonMaxLength).HasDefaultValue("");
        builder
            .Property(l => l.Status)
            .HasDefaultValue(LoanStatus.Waiting)
            .HasSentinel(LoanStatus.Waiting);
        builder
            .Property(l => l.DecisionNote)
            .HasMaxLength(Loan.DecisionNoteMaxLength)
            .HasDefaultValue("");
        builder.HasOne<Employee>().WithMany().HasForeignKey(l => l.EmployeeId);
        builder.HasOne<LoanType>().WithMany().HasForeignKey(l => l.LoanTypeId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_loans_amount", "amount > 0");
            t.HasCheckConstraint(
                "ck_loans_state",
                "(status = 'Waiting' AND decided_at IS NULL AND paid_out_on IS NULL AND completed_on IS NULL) OR (status IN ('Approved','Rejected') AND decided_at IS NOT NULL AND paid_out_on IS NULL AND completed_on IS NULL) OR (status = 'PaidOut' AND decided_at IS NOT NULL AND paid_out_on IS NOT NULL AND completed_on IS NULL) OR (status = 'Completed' AND decided_at IS NOT NULL AND paid_out_on IS NOT NULL AND completed_on IS NOT NULL)"
            );
            t.HasCheckConstraint(
                "ck_loans_dates",
                "completed_on IS NULL OR (paid_out_on IS NOT NULL AND completed_on >= paid_out_on)"
            );
        });

        builder.HasIndex(l => new { l.OrganizationId, l.Status });
    }
}
