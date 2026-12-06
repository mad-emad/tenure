namespace Tenure.Api.Common.Contracts;

/// <summary>
/// Takes this module's Waiting steps that have no eligible decider left (02-rules/cross-cutting.md
/// X-47). It adds changes to the current unit of work; the caller saves.
/// </summary>
public interface IWaitingSteps
{
    public Task TakeOrphanedStepsAsync(CancellationToken ct);
}
