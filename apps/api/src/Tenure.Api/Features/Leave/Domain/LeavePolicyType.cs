namespace Tenure.Api.Features.Leave.Domain;

/// <summary>Paid leave has a balance; unpaid leave has none and is always allowed (03-data-model.md DM-80).</summary>
public enum LeavePolicyType
{
    Paid,
    Unpaid,
}
