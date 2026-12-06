using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Expenses.Domain;

internal sealed class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder
            .Property(c => c.Name)
            .HasMaxLength(ExpenseCategory.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(c => c.Description)
            .HasMaxLength(ExpenseCategory.DescriptionMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.Icon)
            .HasMaxLength(ExpenseCategory.IconMaxLength)
            .HasDefaultValue("");
        builder.Property(c => c.Color).HasDefaultValue(TagColor.Blue).HasSentinel(TagColor.Blue);
        builder.HasIndex(c => new { c.OrganizationId, c.Name }).IsUnique();
    }
}
