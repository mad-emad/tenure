namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>The state of a loan, in its fixed sequence or Waiting to Rejected (03-data-model.md DM-74).</summary>
public enum LoanStatus
{
    Waiting,
    Approved,
    PaidOut,
    Completed,
    Rejected,
}
