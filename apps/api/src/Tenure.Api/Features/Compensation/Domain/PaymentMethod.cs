namespace Tenure.Api.Features.Compensation.Domain;

/// <summary>How a person is paid (03-data-model.md DM-70, DM-122).</summary>
public enum PaymentMethod
{
    BankTransfer,
    Cash,
    Cheque,
    Other,
}
