using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Hiring.Domain;

internal sealed class CandidateConfiguration : IEntityTypeConfiguration<Candidate>
{
    public void Configure(EntityTypeBuilder<Candidate> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Name).HasMaxLength(Candidate.NameMaxLength);
        builder.Property(c => c.Email).HasMaxLength(Candidate.EmailMaxLength);
        builder.Property(c => c.Phone).HasMaxLength(Candidate.PhoneMaxLength).HasDefaultValue("");
        builder
            .Property(c => c.JobTitle)
            .HasMaxLength(Candidate.JobTitleMaxLength)
            .HasDefaultValue("");
        builder.HasOne<Department>().WithMany().HasForeignKey(c => c.DepartmentId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(c => c.HiredEmployeeId);
        // One candidate becomes at most one employee and the reverse.
        builder
            .HasIndex(c => c.HiredEmployeeId)
            .IsUnique()
            .HasFilter("hired_employee_id IS NOT NULL");
    }
}
