namespace Tenure.Api.Features.People.Domain;

/// <summary>A person's lifecycle state, derived from the dates and the account, never stored (03-data-model.md DM-41).</summary>
public enum LifecycleState
{
    Invited,
    Active,
    Ended,
}
