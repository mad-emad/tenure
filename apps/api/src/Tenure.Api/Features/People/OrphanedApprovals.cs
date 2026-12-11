using Tenure.Api.Common.Contracts;

namespace Tenure.Api.Features.People;

// Exit approval uses EmployeeDirectory, which needs PeopleGuards. Only the outer
// lifecycle commands may dispatch waiting steps, otherwise resolution is cyclic.
public sealed class OrphanedApprovals(IEnumerable<IWaitingSteps> waitingSteps)
{
    /// <summary>
    /// Lets every module take the Waiting steps the saved change left without a decider (X-47).
    /// Called after the change is saved inside the caller's transaction, so the owners' queries
    /// see it; the caller saves again and commits.
    /// </summary>
    public async Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        foreach (var steps in waitingSteps)
        {
            await steps.TakeOrphanedStepsAsync(ct);
        }
    }
}
