namespace Tenure.Api.Features.Hiring.Domain;

/// <summary>The state of a job offer; Rejected means the candidate declined (03-data-model.md DM-122).</summary>
public enum JobOfferStatus
{
    Draft,
    Released,
    Accepted,
    Rejected,
}
