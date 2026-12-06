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

    /// <summary>Fixed once approved, as is <see cref="Reason"/>.</summary>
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
}
