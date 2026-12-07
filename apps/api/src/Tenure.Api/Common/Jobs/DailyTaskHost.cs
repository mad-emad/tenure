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
/// own that enters that organization (ISO-14). The last date run is kept in memory, for the
/// organizations that still exist; a failure (listing the organizations, resolving a time zone,
/// a task) is logged and never stops the host or the other organizations (API-39).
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
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // An unhandled exception would stop the whole host; the next tick tries again.
                LogTickFailed(logger, exception);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>The number of (task, organization) pairs whose last run is remembered.</summary>
    internal int RememberedRuns => lastRun.Count;

    /// <summary>One tick: every organization, every task not yet run for its local date.</summary>
    public async Task RunOnceAsync(CancellationToken ct)
    {
        List<(Guid Id, string TimeZone)> organizations;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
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
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogListingFailed(logger, exception);
            return;
        }

        // A deleted organization (a cleaned-up demo) is forgotten, so memory does not grow.
        var existing = organizations.Select(o => o.Id).ToHashSet();
        foreach (var key in lastRun.Keys.Where(key => !existing.Contains(key.Organization)))
        {
            lastRun.TryRemove(key, out _);
        }

        var now = clock.GetUtcNow();
        foreach (var (organizationId, timeZone) in organizations)
        {
            DateOnly today;
            try
            {
                today = OrgClock.LocalDate(now, timeZone);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogTimeZoneFailed(logger, exception, organizationId);
                continue;
            }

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
        Message = "Daily tasks could not list the organizations"
    )]
    private static partial void LogListingFailed(ILogger logger, Exception exception);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Daily tasks could not resolve the time zone of organization {OrganizationId}"
    )]
    private static partial void LogTimeZoneFailed(
        ILogger logger,
        Exception exception,
        Guid organizationId
    );

    [LoggerMessage(Level = LogLevel.Error, Message = "A daily-task tick failed")]
    private static partial void LogTickFailed(ILogger logger, Exception exception);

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
