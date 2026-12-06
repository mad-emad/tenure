using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Expenses.Domain;

internal sealed class ExpenseRequestConfiguration : IEntityTypeConfiguration<ExpenseRequest>
{
    public void Configure(EntityTypeBuilder<ExpenseRequest> builder)
    {
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Title).HasMaxLength(ExpenseRequest.TitleMaxLength);
        builder
            .Property(r => r.Status)
            .HasDefaultValue(ExpenseRequestStatus.Waiting)
            .HasSentinel(ExpenseRequestStatus.Waiting);
        builder
            .Property(r => r.DecisionNote)
            .HasMaxLength(ExpenseRequest.DecisionNoteMaxLength)
            .HasDefaultValue("");
        builder.HasOne<Employee>().WithMany().HasForeignKey(r => r.EmployeeId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_expense_requests_decision",
                "(status IN ('Approved','Rejected','Paid')) = (decided_at IS NOT NULL)"
            );
            t.HasCheckConstraint(
                "ck_expense_requests_paid",
                "(status = 'Paid') = (paid_at IS NOT NULL)"
            );
        });

        builder.HasIndex(r => new { r.OrganizationId, r.Status });
    }
}
