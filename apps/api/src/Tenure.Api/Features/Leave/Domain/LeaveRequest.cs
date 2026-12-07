using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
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

    /// <summary>
    /// Approved by a person (the state table of 02-rules/leave.md); the handler has re-checked
    /// LEAVE-55, LEAVE-63 and the end date. Refuses a request that is no longer Waiting and the
    /// requester as decider, independently of the access service (AUTHZ-10, LEAVE-72).
    /// </summary>
    public void Approve(Guid deciderId, DateTimeOffset at, string? note)
    {
        EnsureDecidableBy(deciderId);
        Status = LeaveRequestStatus.Approved;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note ?? "";
    }

    /// <summary>Approved by the system because no one else may decide it (X-47).</summary>
    public void ApproveAutomatically(DateTimeOffset at, string note)
    {
        EnsureWaiting();
        Status = LeaveRequestStatus.Approved;
        DecidedBy = null;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>
    /// Rejected with a note; its leave days stop being live, which releases the reservation
    /// (DM-154). The same refusals as <see cref="Approve"/>.
    /// </summary>
    public void Reject(
        Guid deciderId,
        DateTimeOffset at,
        string note,
        IEnumerable<LeaveRequestDay> days
    )
    {
        EnsureDecidableBy(deciderId);
        Status = LeaveRequestStatus.Rejected;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note;
        Release(days);
    }

    /// <summary>
    /// Cancelled and kept (LEAVE-71); its leave days stop being live (DM-154). A Waiting request is
    /// cancelled by its requester only. Approved leave is cancelled by someone else (AUTHZ-10),
    /// only while its first leave day is after today (LEAVE-73), with a note that becomes the
    /// decision note, because cancelling approved leave is a decision (04-security.md section 4.4).
    /// </summary>
    public void Cancel(
        Guid actorId,
        DateTimeOffset at,
        string? note,
        DateOnly today,
        DateOnly firstLeaveDay,
        IEnumerable<LeaveRequestDay> days
    )
    {
        if (Status == LeaveRequestStatus.Waiting)
        {
            if (actorId != EmployeeId)
            {
                throw new DomainException(CommonErrors.Forbidden);
            }
        }
        else if (Status == LeaveRequestStatus.Approved)
        {
            if (actorId == EmployeeId)
            {
                throw new DomainException(AccessErrors.LeaveOwnRequest);
            }

            if (firstLeaveDay <= today)
            {
                throw DomainException.StateChanged(Status);
            }

            DecisionNote = note ?? "";
        }
        else
        {
            throw DomainException.StateChanged(Status);
        }

        Status = LeaveRequestStatus.Cancelled;
        CancelledBy = actorId;
        CancelledAt = at;
        Release(days);
    }

    private static void Release(IEnumerable<LeaveRequestDay> days)
    {
        foreach (var day in days)
        {
            day.Release();
        }
    }

    // AUTHZ-10 step 1 before step 3, the order the access service answers in.
    private void EnsureDecidableBy(Guid deciderId)
    {
        if (deciderId == EmployeeId)
        {
            throw new DomainException(AccessErrors.LeaveOwnRequest);
        }

        EnsureWaiting();
    }

    private void EnsureWaiting()
    {
        if (Status != LeaveRequestStatus.Waiting)
        {
            throw DomainException.StateChanged(Status);
        }
    }
}
