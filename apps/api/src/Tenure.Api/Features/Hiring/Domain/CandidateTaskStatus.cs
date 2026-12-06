namespace Tenure.Api.Features.Hiring.Domain;

/// <summary>The outcome of a candidate task (03-data-model.md DM-121).</summary>
public enum CandidateTaskStatus
{
    NotStarted,
    InProgress,
    Passed,
    Failed,
}
