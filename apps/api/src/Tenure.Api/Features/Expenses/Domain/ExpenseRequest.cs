using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Expenses.Domain;

/// <summary>
/// A claim for reimbursement made of one or more items; the total is computed when read
/// (03-data-model.md DM-88).
/// </summary>
public sealed class ExpenseRequest : ITenantOwned, IAudited, IHasStatus
{
    public const int TitleMaxLength = 200;
    public const int DecisionNoteMaxLength = 500;

    private ExpenseRequest() { } // for EF Core

    public ExpenseRequest(Guid employeeId, string title)
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        Title = title;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor

    /// <summary>The claimant.</summary>
    public Guid EmployeeId { get; private set; }

    public string Title { get; private set; } = "";
    public ExpenseRequestStatus Status { get; private set; } = ExpenseRequestStatus.Waiting;
    public Guid? DecidedBy { get; private set; }
    public DateTimeOffset? DecidedAt { get; private set; }
    public string DecisionNote { get; private set; } = "";

    /// <summary>Null with <see cref="PaidAt"/> set means marked paid automatically (X-47).</summary>
    public Guid? PaidBy { get; private set; }

    /// <summary>Set by the server when marked paid; never sent by a client.</summary>
    public DateTimeOffset? PaidAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>
    /// The owner edits the title while the request is Waiting (EXP-14); the status never changes
    /// here (EXP-25). Refuses a request that has left Waiting (EXP-16).
    /// </summary>
    public void Retitle(string title)
    {
        EnsureWaiting();
        Title = title;
    }

    /// <summary>
    /// Refuses any change to a request that has left Waiting: edit, withdraw, receipts (EXP-16).
    /// </summary>
    public void EnsureWaiting()
    {
        if (Status != ExpenseRequestStatus.Waiting)
        {
            throw DomainException.StateChanged(Status);
        }
    }

    /// <summary>
    /// Approved by the manager of the person or an Admin, with an optional note (EXP-21). Refuses
    /// the requester and a request that is no longer Waiting, independently of the access service
    /// (AUTHZ-10).
    /// </summary>
    public void Approve(Guid deciderId, DateTimeOffset at, string? note)
    {
        EnsureNotRequester(deciderId);
        EnsureWaiting();
        Status = ExpenseRequestStatus.Approved;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = note ?? "";
    }

    /// <summary>Approved by the system because no one else may decide it (EXP-24, X-47).</summary>
    public void ApproveAutomatically(DateTimeOffset at, string note)
    {
        EnsureWaiting();
        Status = ExpenseRequestStatus.Approved;
        DecidedBy = null;
        DecidedAt = at;
        DecisionNote = note;
    }

    /// <summary>Rejected with a required reason (EXP-22); final. The same refusals as <see cref="Approve"/>.</summary>
    public void Reject(Guid deciderId, DateTimeOffset at, string reason)
    {
        EnsureNotRequester(deciderId);
        EnsureWaiting();
        Status = ExpenseRequestStatus.Rejected;
        DecidedBy = deciderId;
        DecidedAt = at;
        DecisionNote = reason;
    }

    /// <summary>
    /// An Admin marks an approved request paid; the instant is the server's (EXP-23). Refuses the
    /// requester and any request that is not Approved (AUTHZ-10).
    /// </summary>
    public void MarkPaid(Guid payerId, DateTimeOffset at)
    {
        EnsureNotRequester(payerId);
        EnsureApproved();
        Status = ExpenseRequestStatus.Paid;
        PaidBy = payerId;
        PaidAt = at;
    }

    /// <summary>Marked paid by the system because no other Admin may (EXP-23, EXP-24, X-47).</summary>
    public void MarkPaidAutomatically(DateTimeOffset at)
    {
        EnsureApproved();
        Status = ExpenseRequestStatus.Paid;
        PaidBy = null;
        PaidAt = at;
    }

    // AUTHZ-10 step 1 before step 3, the order the access service answers in.
    private void EnsureNotRequester(Guid deciderId)
    {
        if (deciderId == EmployeeId)
        {
            throw new DomainException(AccessErrors.ExpensesOwnRequest);
        }
    }

    private void EnsureApproved()
    {
        if (Status != ExpenseRequestStatus.Approved)
        {
            throw DomainException.StateChanged(Status);
        }
    }
}
