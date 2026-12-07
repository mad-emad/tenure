using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Jobs;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// The daily-task host runs each task once per organization and local date (05-architecture.md
/// §3.4, 04-security.md ISO-14). It moves its own clock, so it has its own database and API
/// (07-testing.md TEST-18).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class DailyTaskHostTests : IAsyncLifetime
{
    private readonly RunLog _runs = new();
    private IsolatedDatabase _database = null!;
    private ApiFactory _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _database = await TestDatabase.CreateIsolatedAsync(Ct);
        _api = new ApiFactory(_database.ConnectionString, TestClock.Create(), services =>
        {
            services.AddSingleton(_runs);
            services.AddScoped<IDailyTask, CountingTask>();
        });
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Fact]
    [Trait("Req", "ISO-14")]
    public async Task Each_organization_runs_once_per_local_date()
    {
        // 10:00 UTC is 05:00 in New York and 19:00 in Tokyo on 2027-03-10.
        var newYork = await CreateAsync(OrganizationProfile.Minimal, "America/New_York");
        var tokyo = await CreateAsync(OrganizationProfile.Demo, "Asia/Tokyo");
        var host = _api.Services.GetRequiredService<DailyTaskHost>();

        await host.RunOnceAsync(Ct);
        await host.RunOnceAsync(Ct);
        // Six hours later Tokyo has a new date and New York does not.
        _api.Clock.Advance(TimeSpan.FromHours(6));
        await host.RunOnceAsync(Ct);

        Assert.Equal(
            [
                (newYork, new DateOnly(2027, 3, 10)),
                (tokyo, new DateOnly(2027, 3, 10)),
                (tokyo, new DateOnly(2027, 3, 11)),
            ],
            _runs.Entries.OrderBy(r => r.Date).ThenBy(r => r.Organization == tokyo)
        );
    }

    [Fact]
    [Trait("Req", "API-39")]
    public async Task An_unknown_time_zone_is_skipped_and_the_others_still_run()
    {
        var broken = await CreateAsync(OrganizationProfile.Minimal, "America/New_York");
        var healthy = await CreateAsync(OrganizationProfile.Demo, "Asia/Tokyo");
        await ChangeOrganizationAsync(broken, (db, organization) =>
            db.Entry(organization).Property(o => o.TimeZone).CurrentValue = "Nowhere/Unknown"
        );

        await _api.Services.GetRequiredService<DailyTaskHost>().RunOnceAsync(Ct);

        Assert.Equal([healthy], _runs.Entries.Select(r => r.Organization));
    }

    [Fact]
    [Trait("Req", "API-39")]
    public async Task A_deleted_organization_is_forgotten()
    {
        var kept = await CreateAsync(OrganizationProfile.Minimal, "America/New_York");
        var deleted = await CreateAsync(OrganizationProfile.Demo, "Asia/Tokyo");
        var host = _api.Services.GetRequiredService<DailyTaskHost>();
        await host.RunOnceAsync(Ct);
        // Each organization remembers one run per registered task.
        var perOrganization = host.RememberedRuns / 2;
        await ChangeOrganizationAsync(deleted, (db, organization) => db.Remove(organization));

        await host.RunOnceAsync(Ct);

        Assert.Equal(perOrganization, host.RememberedRuns);
        Assert.Contains(_runs.Entries, r => r.Organization == kept);
    }

    [Fact]
    [Trait("Req", "API-39")]
    public async Task A_database_that_cannot_be_reached_is_logged_not_thrown()
    {
        await using var unreachable = new ApiFactory(
            "Host=127.0.0.1;Port=1;Database=none;Timeout=1"
        );

        var failure = await Record.ExceptionAsync(() =>
            unreachable.Services.GetRequiredService<DailyTaskHost>().RunOnceAsync(Ct)
        );

        Assert.Null(failure);
    }

    // Organizations are a global type, so a plain scope loads and saves one.
    private async Task ChangeOrganizationAsync(Guid id, Action<AppDbContext, Organization> change)
    {
        await using var scope = _api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        change(db, await db.Set<Organization>().SingleAsync(o => o.Id == id, Ct));
        await db.SaveChangesAsync(Ct);
    }

    private async Task<Guid> CreateAsync(OrganizationProfile profile, string timeZone)
    {
        await using var scope = _api.Services.CreateAsyncScope();
        var created = await scope
            .ServiceProvider.GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                profile,
                new NewOrganization
                {
                    Name = $"Daily {timeZone}",
                    TimeZone = timeZone,
                    Currency = "USD",
                    CompanyName = "Daily Company",
                    AdminName = "Dana Daily",
                    AdminEmail = $"dana.{Guid.NewGuid():N}@example.test",
                    AdminPassword = TestOrganization.Password,
                    DemoEndsAt = _api.Clock.GetUtcNow().AddHours(4),
                },
                Ct
            );
        return created.OrganizationId;
    }

    private sealed class RunLog
    {
        public ConcurrentQueue<(Guid Organization, DateOnly Date)> Entries { get; } = new();
    }

    // Records each run, and that it ran inside the organization it was given.
    private sealed class CountingTask(RunLog runs, TenantContext tenant) : IDailyTask
    {
        public Task RunAsync(Guid organizationId, DateOnly organizationToday, CancellationToken ct)
        {
            Assert.Equal(organizationId, tenant.OrganizationId);
            runs.Entries.Enqueue((organizationId, organizationToday));
            return Task.CompletedTask;
        }
    }
}
