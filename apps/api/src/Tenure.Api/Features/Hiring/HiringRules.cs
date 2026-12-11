using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring;

/// <summary>Pure calculations and limits for Hiring (02-rules/hiring.md, API-09).</summary>
public static class HiringRules
{
    public const int MaxEmailLength = 254;
    public const int MaxOfferDocuments = 5;
    public const decimal MaxMoneyAmount = 9_999_999_999.99m;

    /// <summary>
    /// Derives a candidate's stage from their hired link, offer and tasks (HIRE-03, DM-125).
    /// </summary>
    public static CandidateStage StageOf(
        Guid? hiredEmployeeId,
        JobOfferStatus? offerStatus,
        DateOnly? offerValidUntil,
        bool hasTasks,
        DateOnly today
    )
    {
        if (hiredEmployeeId is not null)
        {
            return CandidateStage.Hired;
        }

        if (offerStatus is { } status)
        {
            return status switch
            {
                JobOfferStatus.Accepted => CandidateStage.OfferAccepted,
                JobOfferStatus.Rejected => CandidateStage.OfferDeclined,
                JobOfferStatus.Released when offerValidUntil is { } until && today > until =>
                    CandidateStage.OfferExpired,
                JobOfferStatus.Released => CandidateStage.OfferReleased,
                _ => CandidateStage.OfferInProgress,
            };
        }

        return hasTasks ? CandidateStage.Preboarding : CandidateStage.NotStarted;
    }

    /// <summary>HIRE-24: a Released offer past its validity date is expired.</summary>
    public static bool IsOfferExpired(JobOfferStatus status, DateOnly validUntil, DateOnly today) =>
        status == JobOfferStatus.Released && today > validUntil;

    /// <summary>HIRE-23: Release is allowed while Draft and today &lt;= validUntil &lt;= joiningDate.</summary>
    public static bool CanReleaseOffer(
        JobOfferStatus status,
        DateOnly validUntil,
        DateOnly joiningDate,
        DateOnly today
    ) => status == JobOfferStatus.Draft && validUntil >= today && joiningDate >= validUntil;

    /// <summary>HIRE-25: an answer may be recorded once while Released and not expired.</summary>
    public static bool CanRecordOfferAnswer(
        JobOfferStatus status,
        DateOnly validUntil,
        DateOnly today
    ) => status == JobOfferStatus.Released && today <= validUntil;

    /// <summary>HIRE-12: Passed and Failed require feedback text.</summary>
    public static bool RequiresFeedback(CandidateTaskStatus status) =>
        status is CandidateTaskStatus.Passed or CandidateTaskStatus.Failed;

    /// <summary>X-12: at most two decimals; never silently rounded.</summary>
    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;
}
