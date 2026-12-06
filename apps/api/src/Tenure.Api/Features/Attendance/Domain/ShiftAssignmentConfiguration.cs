using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.Domain;

internal sealed class ShiftAssignmentConfiguration : IEntityTypeConfiguration<ShiftAssignment>
{
    public void Configure(EntityTypeBuilder<ShiftAssignment> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder
            .Property(a => a.Note)
            .HasMaxLength(ShiftAssignment.NoteMaxLength)
            .HasDefaultValue("");
        // A person is created with an assignment, and "Cancel invitation" removes both (DM-64).
        builder
            .HasOne<Employee>()
            .WithMany()
            .HasForeignKey(a => a.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Shift>().WithMany().HasForeignKey(a => a.ShiftId);
        builder.HasIndex(a => new { a.EmployeeId, a.StartsOn }).IsUnique();
    }
}
