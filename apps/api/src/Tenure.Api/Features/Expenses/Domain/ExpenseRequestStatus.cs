namespace Tenure.Api.Features.Expenses.Domain;

/// <summary>The state of an expense request; one withdrawn while Waiting is deleted (03-data-model.md DM-88).</summary>
public enum ExpenseRequestStatus
{
    Waiting,
    Approved,
    Rejected,
    Paid,
}
