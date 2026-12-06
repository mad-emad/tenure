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
}
