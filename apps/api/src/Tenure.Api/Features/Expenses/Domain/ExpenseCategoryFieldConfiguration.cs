using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Expenses.Domain;

internal sealed class ExpenseCategoryFieldConfiguration
    : IEntityTypeConfiguration<ExpenseCategoryField>
{
    public void Configure(EntityTypeBuilder<ExpenseCategoryField> builder)
    {
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder
            .Property(f => f.Name)
            .HasMaxLength(ExpenseCategoryField.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder.Property(f => f.IsMandatory).HasDefaultValue(false);
        builder.Property(f => f.Position).HasDefaultValue(0);
        builder
            .HasOne<ExpenseCategory>()
            .WithMany()
            .HasForeignKey(f => f.ExpenseCategoryId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(f => new { f.ExpenseCategoryId, f.Name }).IsUnique();
    }
}
