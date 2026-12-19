using Tenure.Api.Common.Contracts;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// Counts the calls People makes to hand over orphaned Waiting steps (cross-cutting.md X-47), so a
/// People test can check each call without the request modules that implement
/// <see cref="IWaitingSteps"/>.
/// </summary>
public sealed class FakeWaitingSteps : IWaitingSteps
{
    private int _calls;

    public int Calls => _calls;

    public Task TakeOrphanedStepsAsync(CancellationToken ct)
    {
        Interlocked.Increment(ref _calls);
        return Task.CompletedTask;
    }
}
