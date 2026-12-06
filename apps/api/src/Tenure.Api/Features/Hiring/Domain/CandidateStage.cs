namespace Tenure.Api.Features.Hiring.Domain;

/// <summary>A candidate's stage, derived from the offer and tasks and never stored (03-data-model.md DM-125, HIRE-03).</summary>
public enum CandidateStage
{
    NotStarted,
    Preboarding,
    OfferInProgress,
    OfferReleased,
    OfferExpired,
    OfferDeclined,
    OfferAccepted,
    Hired,
}
