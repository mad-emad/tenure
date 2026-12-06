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
        builder
            .Property(e => e.WorkType)
            .HasDefaultValue(WorkType.Permanent)
            .HasSentinel(WorkType.Permanent);
        builder
            .Property(e => e.TimeType)
            .HasDefaultValue(TimeType.FullTime)
            .HasSentinel(TimeType.FullTime);
        builder
            .Property(e => e.WorkLocation)
            .HasMaxLength(Employee.WorkLocationMaxLength)
            .HasDefaultValue("");
        builder
            .Property(e => e.NoticePeriod)
            .HasDefaultValue(NoticePeriod.None)
            .HasSentinel(NoticePeriod.None);
        ConfigurePersonalDetails(builder);

        builder.HasOne<Company>().WithMany().HasForeignKey(e => e.CompanyId);
        builder.HasOne<Department>().WithMany().HasForeignKey(e => e.DepartmentId);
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

    // Private details, contact details and emergency contact (DM-40 field groups).
    private static void ConfigurePersonalDetails(EntityTypeBuilder<Employee> builder)
    {
        builder
            .Property(e => e.Nationality)
            .HasMaxLength(Employee.NationalityMaxLength)
            .HasDefaultValue("");
        builder
            .Property(e => e.PersonalEmail)
            .HasMaxLength(Employee.EmailMaxLength)
            .HasDefaultValue("");
        builder.Property(e => e.Phone).HasMaxLength(Employee.PhoneMaxLength).HasDefaultValue("");
        builder
            .Property(e => e.Address)
            .HasMaxLength(Employee.AddressMaxLength)
            .HasDefaultValue("");
        builder
            .Property(e => e.EmergencyContactName)
            .HasMaxLength(Employee.EmergencyContactNameMaxLength)
            .HasDefaultValue("");
        builder
            .Property(e => e.EmergencyContactPhone)
            .HasMaxLength(Employee.PhoneMaxLength)
            .HasDefaultValue("");
        builder
            .Property(e => e.EmergencyContactRelation)
            .HasMaxLength(Employee.EmergencyContactRelationMaxLength)
            .HasDefaultValue("");
    }
}
