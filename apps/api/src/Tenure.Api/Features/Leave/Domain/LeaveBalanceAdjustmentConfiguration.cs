using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Domain;

internal sealed class LeaveBalanceAdjustmentConfiguration
    : IEntityTypeConfiguration<LeaveBalanceAdjustment>
{
    public void Configure(EntityTypeBuilder<LeaveBalanceAdjustment> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.BalanceDays).HasPrecision(5, 2);
        builder.Property(a => a.Reason).HasMaxLength(LeaveBalanceAdjustment.ReasonMaxLength);
        builder.HasOne<Employee>().WithMany().HasForeignKey(a => a.EmployeeId);
        builder.HasOne<LeavePolicy>().WithMany().HasForeignKey(a => a.LeavePolicyId);
        builder.HasIndex(a => new { a.EmployeeId, a.LeavePolicyId }).IsUnique();
    }
}
