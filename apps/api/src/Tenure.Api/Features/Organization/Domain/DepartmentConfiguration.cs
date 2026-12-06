using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.Domain;

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder
            .Property(d => d.Name)
            .HasMaxLength(Department.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(d => d.Description)
            .HasMaxLength(Department.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.HasIndex(d => new { d.OrganizationId, d.Name }).IsUnique();
    }
}
