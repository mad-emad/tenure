using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Compensation.Domain;

internal sealed class SalaryComponentConfiguration : IEntityTypeConfiguration<SalaryComponent>
{
    public void Configure(EntityTypeBuilder<SalaryComponent> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder
            .Property(c => c.Name)
            .HasMaxLength(SalaryComponent.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(c => c.Description)
            .HasMaxLength(SalaryComponent.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.Property(c => c.IsActive).HasDefaultValue(true).HasSentinel(true);
        builder.HasIndex(c => new { c.OrganizationId, c.Name }).IsUnique();
    }
}
