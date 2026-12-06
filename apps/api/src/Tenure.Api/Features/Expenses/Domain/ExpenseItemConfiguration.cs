using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Expenses.Domain;

internal sealed class ExpenseItemConfiguration : IEntityTypeConfiguration<ExpenseItem>
{
    public void Configure(EntityTypeBuilder<ExpenseItem> builder)
    {
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Title).HasMaxLength(ExpenseItem.TitleMaxLength);
        builder
            .Property(i => i.BillNumber)
            .HasMaxLength(ExpenseItem.BillNumberMaxLength)
            .HasDefaultValue("");
        builder
            .Property(i => i.Details)
            .HasMaxLength(ExpenseItem.DetailsMaxLength)
            .HasDefaultValue("");
        builder
            .HasOne<ExpenseRequest>()
            .WithMany()
            .HasForeignKey(i => i.ExpenseRequestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ExpenseCategory>().WithMany().HasForeignKey(i => i.ExpenseCategoryId);
        builder.ToTable(t => t.HasCheckConstraint("ck_expense_items_amount", "amount > 0"));
    }
}
