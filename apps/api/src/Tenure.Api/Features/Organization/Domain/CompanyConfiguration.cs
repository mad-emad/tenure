using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.Domain;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder
            .Property(c => c.Name)
            .HasMaxLength(Company.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(c => c.LegalName)
            .HasMaxLength(Company.LegalNameMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.RegistrationNumber)
            .HasMaxLength(Company.RegistrationNumberMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.BusinessType)
            .HasMaxLength(Company.ShortTextMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.Sector)
            .HasMaxLength(Company.ShortTextMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.BusinessDescription)
            .HasMaxLength(Company.BusinessDescriptionMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.Country)
            .HasMaxLength(Company.ShortTextMaxLength)
            .HasDefaultValue("");
        builder
            .Property(c => c.Region)
            .HasMaxLength(Company.ShortTextMaxLength)
            .HasDefaultValue("");
        builder.Property(c => c.City).HasMaxLength(Company.ShortTextMaxLength).HasDefaultValue("");
        builder.Property(c => c.Address).HasMaxLength(Company.AddressMaxLength).HasDefaultValue("");
        builder
            .Property(c => c.PostalCode)
            .HasMaxLength(Company.PostalCodeMaxLength)
            .HasDefaultValue("");

        builder.HasOne<Company>().WithMany().HasForeignKey(c => c.ParentCompanyId);
        builder.ToTable(t =>
            t.HasCheckConstraint("ck_companies_parent_not_self", "parent_company_id <> id")
        );
        builder.HasIndex(c => new { c.OrganizationId, c.Name }).IsUnique();
    }
}
