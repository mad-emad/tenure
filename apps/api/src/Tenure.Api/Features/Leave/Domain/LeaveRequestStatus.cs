namespace Tenure.Api.Features.Leave.Domain;

/// <summary>The state of a leave request; a cancelled request is kept (03-data-model.md DM-82).</summary>
public enum LeaveRequestStatus
{
    Waiting,
    Approved,
    Rejected,
    Cancelled,
}
