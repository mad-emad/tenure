using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Expenses.Domain;

internal sealed class ExpenseItemFieldValueConfiguration
    : IEntityTypeConfiguration<ExpenseItemFieldValue>
{
    public void Configure(EntityTypeBuilder<ExpenseItemFieldValue> builder)
    {
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.Property(v => v.Value).HasMaxLength(ExpenseItemFieldValue.ValueMaxLength);
        builder
            .HasOne<ExpenseItem>()
            .WithMany()
            .HasForeignKey(v => v.ExpenseItemId)
            .OnDelete(DeleteBehavior.Cascade);
        // A field that has values cannot be removed from its category.
        builder
            .HasOne<ExpenseCategoryField>()
            .WithMany()
            .HasForeignKey(v => v.ExpenseCategoryFieldId);
        builder
            .HasIndex(v => new { v.ExpenseItemId, v.ExpenseCategoryFieldId })
            .IsUnique()
            .HasDatabaseName("ux_expense_item_field_values_item_field");
    }
}
