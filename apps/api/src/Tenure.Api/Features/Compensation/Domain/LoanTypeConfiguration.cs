using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Compensation.Domain;

internal sealed class LoanTypeConfiguration : IEntityTypeConfiguration<LoanType>
{
    public void Configure(EntityTypeBuilder<LoanType> builder)
    {
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder
            .Property(t => t.Name)
            .HasMaxLength(LoanType.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(t => t.Description)
            .HasMaxLength(LoanType.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.Property(t => t.IsActive).HasDefaultValue(true).HasSentinel(true);
        builder.HasIndex(t => new { t.OrganizationId, t.Name }).IsUnique();
    }
}
