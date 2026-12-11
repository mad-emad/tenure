using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Hiring.Domain;

/// <summary>
/// A pre-boarding task a candidate completes, with feedback from an employee an Admin chooses
/// (03-data-model.md DM-121).
/// </summary>
public sealed class CandidateTask : ITenantOwned, IAudited, IHasStatus
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int FeedbackMaxLength = 2000;

    private CandidateTask() { } // for EF Core

    public CandidateTask(
        Guid candidateId,
        string name,
        string description,
        DateOnly startsOn,
        DateOnly endsOn,
        Guid? feedbackProviderId
    )
    {
        if (endsOn < startsOn)
        {
            throw new InvalidRequestException(
                "endsOn",
                "The end date must be on or after the start date."
            );
        }

        Id = Guid.CreateVersion7();
        CandidateId = candidateId;
        Name = name;
        Description = description;
        StartsOn = startsOn;
        EndsOn = endsOn;
        FeedbackProviderId = feedbackProviderId;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid CandidateId { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public DateOnly StartsOn { get; private set; }
    public DateOnly EndsOn { get; private set; }
    public Guid? FeedbackProviderId { get; private set; }
    public CandidateTaskStatus Status { get; private set; } = CandidateTaskStatus.NotStarted;
    public string Feedback { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Updates task details and assignment while the candidate is not hired (HIRE-10, HIRE-11).</summary>
    public void Edit(
        string name,
        string? description,
        DateOnly startsOn,
        DateOnly endsOn,
        Guid? feedbackProviderId
    )
    {
        if (endsOn < startsOn)
        {
            throw new InvalidRequestException(
                "endsOn",
                "The end date must be on or after the start date."
            );
        }

        Name = name;
        Description = description ?? "";
        StartsOn = startsOn;
        EndsOn = endsOn;
        FeedbackProviderId = feedbackProviderId;
    }

    /// <summary>
    /// Updates the outcome and feedback (HIRE-12): Passed and Failed require feedback, and any
    /// status may follow any other while the candidate is not hired.
    /// </summary>
    public void RecordFeedback(CandidateTaskStatus status, string? feedback)
    {
        var text = (feedback ?? "").Trim();
        if (HiringRules.RequiresFeedback(status) && text.Length == 0)
        {
            throw new InvalidRequestException(
                "feedback",
                "Enter feedback before marking this task passed or failed."
            );
        }

        Status = status;
        Feedback = text;
    }
}
