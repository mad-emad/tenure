using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Leave.Domain;

/// <summary>
/// An Admin's correction of one person's balance for one Paid policy: from
/// <see cref="EffectiveOn"/> the calculation starts from <see cref="BalanceDays"/>
/// (03-data-model.md DM-81).
/// </summary>
public sealed class LeaveBalanceAdjustment : ITenantOwned, IAudited
{
    public const int ReasonMaxLength = 500;

    private LeaveBalanceAdjustment() { } // for EF Core

    public LeaveBalanceAdjustment(
        Guid employeeId,
        Guid leavePolicyId,
        decimal balanceDays,
        DateOnly effectiveOn,
        string reason
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        LeavePolicyId = leavePolicyId;
        BalanceDays = balanceDays;
        EffectiveOn = effectiveOn;
        Reason = reason;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeId { get; private set; }
    public Guid LeavePolicyId { get; private set; }
    public decimal BalanceDays { get; private set; }
    public DateOnly EffectiveOn { get; private set; }
    public string Reason { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(decimal balanceDays, DateOnly effectiveOn, string reason)
    {
        BalanceDays = balanceDays;
        EffectiveOn = effectiveOn;
        Reason = reason;
    }
}
