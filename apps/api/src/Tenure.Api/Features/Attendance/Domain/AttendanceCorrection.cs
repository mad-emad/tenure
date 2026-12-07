using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Attendance.Domain;

/// <summary>
/// A request to replace a day's punches with a proposed check-in and check-out; filing one never
/// creates an attendance day (03-data-model.md DM-52).
/// </summary>
public sealed class AttendanceCorrection : ITenantOwned, IAudited, IHasStatus
{
    public const int ReasonMaxLength = 500;
    public const int DecisionNoteMaxLength = 500;

    private AttendanceCorrection() { } // for EF Core

    public AttendanceCorrection(
        Guid employeeId,
        DateOnly date,
        string reason,
        DateTimeOffset proposedCheckIn,
        DateTimeOffset proposedCheckOut
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        Date = date;
        Reason = reason;
        ProposedCheckIn = proposedCheckIn;
        ProposedCheckOut = proposedCheckOut;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeId { get; private set; }
    public DateOnly Date { get; private set; }
    public string Reason { get; private set; } = "";
    public DateTimeOffset ProposedCheckIn { get; private set; }
    public DateTimeOffset ProposedCheckOut { get; private set; }
    public AttendanceCorrectionStatus Status { get; private set; } =
        AttendanceCorrectionStatus.Waiting;

    /// <summary>Null with <see cref="DecidedAt"/> set means approved automatically (X-47).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }
    public string DecisionNote { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>
    /// Approved by a person (ATT-54); the handler applies the punches (ATT-55). Refuses a
    /// correction that is no longer Waiting and the requester as decider, independently of the
    /// access service (AUTHZ-10).
    /// </summary>
    public void Approve(Guid deciderId, DateTimeOffset at, string? note)
    {
        EnsureDecidableBy(deciderId);
        Status = AttendanceCorrectionStatus.Approved;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note ?? "";
    }

    /// <summary>Approved by the system because no one else may decide it (X-47).</summary>
    public void ApproveAutomatically(DateTimeOffset at, string note)
    {
        EnsureWaiting();
        Status = AttendanceCorrectionStatus.Approved;
        DecidedBy = null;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>
    /// Rejected with a note (ATT-54); attendance is unchanged. The same refusals as
    /// <see cref="Approve"/> (AUTHZ-10).
    /// </summary>
    public void Reject(Guid deciderId, DateTimeOffset at, string note)
    {
        EnsureDecidableBy(deciderId);
        Status = AttendanceCorrectionStatus.Rejected;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note;
    }

    // AUTHZ-10 step 1 before step 3, the order the access service answers in.
    private void EnsureDecidableBy(Guid deciderId)
    {
        if (deciderId == EmployeeId)
        {
            throw new DomainException(AccessErrors.AttendanceOwnRequest);
        }

        EnsureWaiting();
    }

    private void EnsureWaiting()
    {
        if (Status != AttendanceCorrectionStatus.Waiting)
        {
            throw DomainException.StateChanged(Status);
        }
    }
}
