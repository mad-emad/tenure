namespace Tenure.Api.Features.Exits.Domain;

/// <summary>The state of an exit request; one withdrawn while Waiting is deleted (03-data-model.md DM-123).</summary>
public enum ExitRequestStatus
{
    Waiting,
    Approved,
    Rejected,
}
