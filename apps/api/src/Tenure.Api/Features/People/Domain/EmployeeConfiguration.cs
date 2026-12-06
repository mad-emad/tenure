using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.People.Domain;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.EmployeeNumber).HasMaxLength(Employee.EmployeeNumberMaxLength);
        builder.Property(e => e.Name).HasMaxLength(Employee.NameMaxLength);
        builder
            .Property(e => e.JobTitle)
            .HasMaxLength(Employee.JobTitleMaxLength)
            .HasDefaultValue("");

        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(e => e.ReportingManagerId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_employees_manager_not_self", "reporting_manager_id <> id");
            t.HasCheckConstraint(
                "ck_employees_end_fields",
                "(end_date IS NULL) = (end_reason IS NULL)"
            );
            t.HasCheckConstraint(
                "ck_employees_end_after_joining",
                "end_date IS NULL OR end_date >= joining_date"
            );
        });

        builder.HasIndex(e => new { e.OrganizationId, e.EmployeeNumber }).IsUnique();
        builder.HasIndex(e => new { e.OrganizationId, e.Name });
    }
}
