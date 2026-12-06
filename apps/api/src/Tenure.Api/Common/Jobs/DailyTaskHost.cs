using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.Jobs;

/// <summary>
/// The daily-task host (05-architecture.md API-38 to API-40): every 15 minutes it runs each
/// registered <see cref="IDailyTask"/> once per organization and local date, in a scope of its
/// own that enters that organization (ISO-14). The last date run is kept in memory; a failure is
/// logged and does not stop the others.
/// </summary>
public sealed partial class DailyTaskHost(
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<DailyTaskHost> logger
) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<(Type Task, Guid Organization), DateOnly> lastRun = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);
        do
        {
            await RunOnceAsync(stoppingToken);
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>One tick: every organization, every task not yet run for its local date.</summary>
    public async Task RunOnceAsync(CancellationToken ct)
    {
        List<(Guid Id, string TimeZone)> organizations;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            // Organizations are a global type: listing them needs no filter bypass (ISO-11).
            organizations = (
                await db.Set<Organization>()
                    .AsNoTracking()
                    .Select(o => new { o.Id, o.TimeZone })
                    .ToListAsync(ct)
            )
                .Select(o => (o.Id, o.TimeZone))
                .ToList();
        }

        var now = clock.GetUtcNow();
        foreach (var (organizationId, timeZone) in organizations)
        {
            var today = OrgClock.LocalDate(now, timeZone);
            await RunForOrganizationAsync(organizationId, today, ct);
        }
    }

    private async Task RunForOrganizationAsync(
        Guid organizationId,
        DateOnly today,
        CancellationToken ct
    )
    {
        int taskCount;
        await using (var probe = scopes.CreateAsyncScope())
        {
            taskCount = probe.ServiceProvider.GetServices<IDailyTask>().Count();
        }

        for (var index = 0; index < taskCount; index++)
        {
            await using var scope = scopes.CreateAsyncScope();
            var task = scope.ServiceProvider.GetServices<IDailyTask>().ElementAt(index);
            var key = (task.GetType(), organizationId);
            if (lastRun.TryGetValue(key, out var done) && done >= today)
            {
                continue;
            }

            try
            {
                scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(organizationId);
                await task.RunAsync(organizationId, today, ct);
                lastRun[key] = today;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogTaskFailed(logger, exception, task.GetType().Name, organizationId);
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Daily task {Task} failed for organization {OrganizationId}"
    )]
    private static partial void LogTaskFailed(
        ILogger logger,
        Exception exception,
        string task,
        Guid organizationId
    );
}
