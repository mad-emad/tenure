using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Exits.Domain;

/// <summary>
/// A resignation filed by the person or a termination filed by an Admin. On approval the last
/// working date becomes the employee's end date (03-data-model.md DM-123).
/// </summary>
public sealed class ExitRequest : ITenantOwned, IAudited, IHasStatus
{
    public const int ReasonMaxLength = 2000;
    public const int DecisionNoteMaxLength = 2000;

    private ExitRequest() { } // for EF Core

    public ExitRequest(
        Guid employeeId,
        Guid filedById,
        ExitKind kind,
        DateOnly lastWorkingDate,
        string reason,
        bool discussedWithEmployee
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        FiledById = filedById;
        Kind = kind;
        LastWorkingDate = lastWorkingDate;
        Reason = reason;
        DiscussedWithEmployee = kind == ExitKind.Termination && discussedWithEmployee;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>The person leaving.</summary>
    public Guid EmployeeId { get; private set; }

    /// <summary>The leaver for a resignation, an Admin for a termination; only they edit or withdraw it.</summary>
    public Guid FiledById { get; private set; }

    public ExitKind Kind { get; private set; }
    public DateOnly LastWorkingDate { get; private set; }
    public string Reason { get; private set; } = "";

    /// <summary>For a termination: whether it was discussed with the person first.</summary>
    public bool DiscussedWithEmployee { get; private set; }

    public ExitRequestStatus Status { get; private set; } = ExitRequestStatus.Waiting;

    /// <summary>Null with <see cref="DecidedAt"/> set means approved automatically (X-47).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }
    public string DecisionNote { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Null <see cref="DecidedBy"/> with <see cref="DecidedAt"/> set (X-47).</summary>
    public bool WasApprovedAutomatically =>
        DecidedAt is not null && DecidedBy is null && Status == ExitRequestStatus.Approved;

    /// <summary>Refuses changes once the request has left Waiting (EXIT-05, EXIT-14, X-43).</summary>
    public void EnsureWaiting()
    {
        if (Status != ExitRequestStatus.Waiting)
        {
            throw DomainException.StateChanged(Status);
        }
    }

    /// <summary>The filer edits the date, reason and discussed flag while Waiting (EXIT-05).</summary>
    public void Edit(DateOnly lastWorkingDate, string reason, bool discussedWithEmployee)
    {
        EnsureWaiting();
        LastWorkingDate = lastWorkingDate;
        Reason = reason;
        DiscussedWithEmployee = Kind == ExitKind.Termination && discussedWithEmployee;
    }

    /// <summary>
    /// Waiting -> Approved by an eligible Admin who is neither the leaver nor the filer
    /// (EXIT-10, EXIT-11, AUTHZ-10).
    /// </summary>
    public void Approve(Guid deciderId, DateTimeOffset at, DateOnly today, string? note)
    {
        EnsureDecidableBy(deciderId);
        if (!ExitsRules.CanApproveOnDate(LastWorkingDate, today))
        {
            throw new DomainException(ExitsErrors.LastDayPassed);
        }

        Status = ExitRequestStatus.Approved;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note ?? "";
    }

    /// <summary>Approved by the system because no other Admin may decide it (EXIT-10, X-47).</summary>
    public void ApproveAutomatically(DateTimeOffset at, DateOnly today, string note)
    {
        EnsureWaiting();
        if (!ExitsRules.CanApproveOnDate(LastWorkingDate, today))
        {
            throw new DomainException(ExitsErrors.LastDayPassed);
        }

        Status = ExitRequestStatus.Approved;
        DecidedBy = null;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>Waiting -> Rejected with a required reason (EXIT-10, EXIT-12, AUTHZ-10).</summary>
    public void Reject(Guid deciderId, DateTimeOffset at, string reason)
    {
        EnsureDecidableBy(deciderId);
        Status = ExitRequestStatus.Rejected;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = reason;
    }

    // AUTHZ-10 step 1 before the state check, matching Access.EnsureMayDecideAsync.
    private void EnsureDecidableBy(Guid deciderId)
    {
        if (deciderId == EmployeeId || deciderId == FiledById)
        {
            throw new DomainException(AccessErrors.ExitsOwnRequest);
        }

        EnsureWaiting();
    }
}
