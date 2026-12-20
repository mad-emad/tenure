using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// Deletes ended demo organizations (09-demo.md DEMO-62, DEMO-63; 05-architecture.md API-38).
/// It runs only while the demo is enabled: first one minute after start, then every 15 minutes.
/// Each run deletes the demo organizations whose expiry has passed, oldest first, one per
/// transaction through <see cref="IOrganizationFactory.DeleteDemoAsync"/>, until none is left or
/// the run has lasted 60 seconds. A failure is logged and the organization waits for the next
/// run. There is one replica of the API (DEMO-65); a second one would need the runs coordinated.
/// </summary>
public sealed partial class DemoCleanup(
    IServiceScopeFactory scopes,
    IOptions<DemoOptions> options,
    TimeProvider clock,
    ILogger<DemoCleanup> logger
) : BackgroundService
{
    public static readonly TimeSpan FirstRun = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RunBudget = TimeSpan.FromSeconds(60);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            return;
        }

        try
        {
            await Task.Delay(FirstRun, clock, stoppingToken);
            using var timer = new PeriodicTimer(Interval, clock);
            do
            {
                try
                {
                    await RunOnceAsync(stoppingToken);
                }
                // A database that is briefly unreachable must not stop the host (DEMO-62).
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogRunFailure(exception);
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The host is stopping.
        }
    }

    /// <summary>One run; the tests call it directly (07-testing.md TEST-19). Returns how many were deleted.</summary>
    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        var started = clock.GetTimestamp();
        var deleted = 0;
        var failed = new List<Guid>();
        while (clock.GetElapsedTime(started) < RunBudget && !ct.IsCancellationRequested)
        {
            await using var scope = scopes.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var now = clock.GetUtcNow();
            // Organizations are a global table; finding ended ones needs no organization context.
            var next = await services
                .GetRequiredService<AppDbContext>()
                .Set<OrganizationRow>()
                .Where(o => o.IsDemo && o.DemoExpiresAt <= now && !failed.Contains(o.Id))
                .OrderBy(o => o.DemoExpiresAt)
                .Select(o => (Guid?)o.Id)
                .FirstOrDefaultAsync(ct);
            if (next is not { } organizationId)
            {
                break;
            }

            try
            {
                await services
                    .GetRequiredService<IOrganizationFactory>()
                    .DeleteDemoAsync(organizationId, ct);
                deleted++;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                failed.Add(organizationId);
                LogFailure(exception);
            }
        }

        var duration = (long)clock.GetElapsedTime(started).TotalMilliseconds;
        LogRun(deleted, duration);
        return deleted;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Demo cleanup deleted {Count} organizations in {DurationMs} ms"
    )]
    private partial void LogRun(int count, long durationMs);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Demo cleanup could not delete an organization; the next run tries again"
    )]
    private partial void LogFailure(Exception exception);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Demo cleanup could not run; the next run tries again"
    )]
    private partial void LogRunFailure(Exception exception);
}
