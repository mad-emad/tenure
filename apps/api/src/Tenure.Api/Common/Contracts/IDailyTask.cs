namespace Tenure.Api.Common.Contracts;

/// <summary>
/// A module's daily duty, run once per organization and local date by the host in
/// <c>Common/Jobs</c> (05-architecture.md API-39). It must be idempotent (API-40).
/// </summary>
public interface IDailyTask
{
    public Task RunAsync(Guid organizationId, DateOnly organizationToday, CancellationToken ct);
}
