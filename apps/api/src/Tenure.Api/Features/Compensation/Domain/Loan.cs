using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>A loan to one person, tracked by status only (03-data-model.md DM-74).</summary>
public sealed class Loan : ITenantOwned, IAudited, IHasStatus
{
    public const int ReasonMaxLength = 1000;
    public const int DecisionNoteMaxLength = 500;

    private Loan() { } // for EF Core

    public Loan(Guid employeeId, Guid loanTypeId, decimal amount, string reason)
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        LoanTypeId = loanTypeId;
        Amount = amount;
        Reason = reason;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeId { get; private set; }
    public Guid LoanTypeId { get; private set; }

    /// <summary>Fixed once the loan leaves Waiting, as are the type and the reason (LOAN-11).</summary>
    public decimal Amount { get; private set; }

    public string Reason { get; private set; } = "";
    public LoanStatus Status { get; private set; } = LoanStatus.Waiting;

    /// <summary>Null with <see cref="DecidedAt"/> set means approved automatically (X-47).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }
    public string DecisionNote { get; private set; } = "";
    public DateOnly? PaidOutOn { get; private set; }
    public DateOnly? CompletedOn { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Null <see cref="DecidedBy"/> with <see cref="DecidedAt"/> set (X-47).</summary>
    public bool WasApprovedAutomatically =>
        DecidedAt is not null && DecidedBy is null && Status != LoanStatus.Rejected;

    /// <summary>The owner changes the type, amount and reason while it waits (LOAN-11).</summary>
    public void Edit(Guid loanTypeId, decimal amount, string reason)
    {
        EnsureIs(LoanStatus.Waiting);
        LoanTypeId = loanTypeId;
        Amount = amount;
        Reason = reason;
    }

    /// <summary>
    /// "Approve" (LOAN-15): an Admin other than the owner. Refuses the owner and a loan no longer
    /// Waiting, independently of the access service (AUTHZ-10).
    /// </summary>
    public void Approve(Guid deciderId, DateTimeOffset at, string? note)
    {
        EnsureNotOwner(deciderId);
        EnsureIs(LoanStatus.Waiting);
        Status = LoanStatus.Approved;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note ?? "";
    }

    /// <summary>Approved by the system because no other Admin may decide it (LOAN-13, X-47).</summary>
    public void ApproveAutomatically(DateTimeOffset at, string note)
    {
        EnsureIs(LoanStatus.Waiting);
        Status = LoanStatus.Approved;
        DecidedBy = null;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>"Reject" (LOAN-16): an Admin other than the owner, with a reason. Final.</summary>
    public void Reject(Guid deciderId, DateTimeOffset at, string reason)
    {
        EnsureNotOwner(deciderId);
        EnsureIs(LoanStatus.Waiting);
        Status = LoanStatus.Rejected;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = reason;
    }

    /// <summary>
    /// "Mark paid out" (LOAN-17): an Admin other than the owner; the owner only when
    /// <paramref name="noOtherAdmin"/> and the loan was approved automatically.
    /// </summary>
    public void MarkPaidOut(Guid actorId, DateOnly today, bool noOtherAdmin)
    {
        EnsureMayRecord(actorId, noOtherAdmin);
        EnsureIs(LoanStatus.Approved);
        Status = LoanStatus.PaidOut;
        PaidOutOn = today;
    }

    /// <summary>"Mark completed" (LOAN-18): as <see cref="MarkPaidOut"/>, from Paid out. Final.</summary>
    public void MarkCompleted(Guid actorId, DateOnly today, bool noOtherAdmin)
    {
        EnsureMayRecord(actorId, noOtherAdmin);
        EnsureIs(LoanStatus.PaidOut);
        Status = LoanStatus.Completed;
        CompletedOn = today;
    }

    /// <summary>Whether this step is the owner's own, under the exception of LOAN-17 and LOAN-18.</summary>
    public bool IsRecordedByOwner(Guid actorId) => actorId == EmployeeId;

    // The owner records a payment step only after an automatic approval with no other Admin (D64).
    private void EnsureMayRecord(Guid actorId, bool noOtherAdmin)
    {
        if (actorId == EmployeeId && !(noOtherAdmin && WasApprovedAutomatically))
        {
            throw new DomainException(AccessErrors.CompensationOwnRequest);
        }
    }

    // AUTHZ-10 step 1 before the state check, the order the access service answers in.
    private void EnsureNotOwner(Guid deciderId)
    {
        if (deciderId == EmployeeId)
        {
            throw new DomainException(AccessErrors.CompensationOwnRequest);
        }
    }

    // LOAN-19: no transition outside the fixed sequence (X-43).
    private void EnsureIs(LoanStatus expected)
    {
        if (Status != expected)
        {
            throw DomainException.StateChanged(Status);
        }
    }
}
