using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Leave.Domain;

/// <summary>
/// A request for leave on one or more days (03-data-model.md DM-82). Its days are
/// <see cref="LeaveRequestDay"/> rows of half a day each; the count is not stored.
/// </summary>
public sealed class LeaveRequest : ITenantOwned, IAudited, IHasStatus
{
    public const int ReasonMaxLength = 500;
    public const int DecisionNoteMaxLength = 500;
    public const int MaxRangeDays = 365;

    private LeaveRequest() { } // for EF Core

    public LeaveRequest(
        Guid employeeId,
        Guid leavePolicyId,
        DateOnly startDate,
        DateOnly endDate,
        string reason
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        LeavePolicyId = leavePolicyId;
        StartDate = startDate;
        EndDate = endDate;
        Reason = reason;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>The requester; always the signed-in person.</summary>
    public Guid EmployeeId { get; private set; }

    public Guid LeavePolicyId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Reason { get; private set; } = "";
    public LeaveRequestStatus Status { get; private set; } = LeaveRequestStatus.Waiting;

    /// <summary>Null with <see cref="DecidedAt"/> set means approved automatically (X-47).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }
    public string DecisionNote { get; private set; } = "";
    public Guid? CancelledBy { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}
