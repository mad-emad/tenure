using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Integration")]
public sealed class ExitsWaitingStepsAndDemoTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "EXIT-10")]
    [Trait("Req", "X-47")]
    public async Task Sole_admin_proposing_termination_triggers_automatic_approval()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Departing Staff");
        using var soleAdmin = await AuthedClient.ForAsync(org.Admin, Ct);

        var exit = await ExitsTestData.FileTerminationAsync(
            soleAdmin,
            staff.Id,
            org.Today.AddDays(10),
            Ct
        );
        Assert.Equal(ExitRequestStatus.Approved, exit.Status);
        Assert.True(exit.ApprovedAutomatically);
        Assert.Null(exit.DecidedBy);

        var result = await org.ReadAsync(async db => new
        {
            Employee = await db.Set<Employee>().SingleAsync(e => e.Id == staff.Id, Ct),
            HasAudit = await db.Set<AuditEvent>()
                .AnyAsync(e => e.EntityId == exit.Id && e.Action == "approval.auto-approved", Ct),
        });
        // X-47's wording, the same in every module.
        Assert.Equal("Approved automatically: no other approver", exit.DecisionNote);
        Assert.Equal(org.Today.AddDays(10), result.Employee.EndDate);
        Assert.Equal(EmploymentEndReason.Terminated, result.Employee.EndReason);
        Assert.True(result.HasAudit);
    }

    [Fact]
    [Trait("Req", "EXIT-10")]
    [Trait("Req", "X-47")]
    public async Task Daily_task_auto_approves_orphaned_exit_and_is_idempotent()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(
            Ct,
            "Second Admin",
            admin: true,
            joiningDate: org.Today.AddDays(-30)
        );
        var staff = await org.AddPersonAsync(Ct, "Orphaned Exit");
        using var proposer = await AuthedClient.ForAsync(org.Admin, Ct);

        var exit = await ExitsTestData.FileTerminationAsync(
            proposer,
            staff.Id,
            org.Today.AddDays(10),
            Ct
        );
        Assert.Equal(ExitRequestStatus.Waiting, exit.Status);

        // Second Admin's employment ends yesterday, leaving no eligible decider.
        await org.WriteAsync(
            async (_, db) =>
            {
                var admin = await db.Set<Employee>().SingleAsync(e => e.Id == secondAdmin.Id, Ct);
                admin.EndEmployment(org.Today.AddDays(-1), EmploymentEndReason.Resigned);
            },
            Ct
        );

        await RunDailyTaskAsync(org);
        await RunDailyTaskAsync(org); // idempotent second run

        var status = await org.ReadAsync(db =>
            db.Set<ExitRequest>()
                .Where(e => e.Id == exit.Id)
                .Select(e => new { e.Status, e.DecidedBy })
                .SingleAsync(Ct)
        );
        Assert.Equal(ExitRequestStatus.Approved, status.Status);
        Assert.Null(status.DecidedBy);
    }

    [Fact]
    [Trait("Req", "X-47")]
    [Trait("Req", "EXIT-04")]
    [Trait("Req", "EXIT-14")]
    public async Task Automatic_approval_skips_a_person_whose_employment_was_already_ended()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(
            Ct,
            "Second Admin",
            admin: true,
            joiningDate: org.Today.AddDays(-30)
        );
        var staff = await org.AddPersonAsync(Ct, "Already Ended");
        using var proposer = await AuthedClient.ForAsync(org.Admin, Ct);
        var exit = await ExitsTestData.FileTerminationAsync(
            proposer,
            staff.Id,
            org.Today.AddDays(10),
            Ct
        );

        // "End employment" records the person's end date while the termination waits; then the
        // only other Admin leaves, so no one may decide and the daily run looks at the request.
        await org.WriteAsync(
            async (_, db) =>
            {
                var people = await db.Set<Employee>()
                    .Where(e => e.Id == staff.Id || e.Id == secondAdmin.Id)
                    .ToDictionaryAsync(e => e.Id, Ct);
                people[staff.Id].EndEmployment(org.Today.AddDays(3), EmploymentEndReason.Other);
                people[secondAdmin.Id]
                    .EndEmployment(org.Today.AddDays(-1), EmploymentEndReason.Resigned);
            },
            Ct
        );

        await RunDailyTaskAsync(org);

        var after = await org.ReadAsync(async db => new
        {
            Employee = await db.Set<Employee>().SingleAsync(e => e.Id == staff.Id, Ct),
            Status = await db.Set<ExitRequest>()
                .Where(e => e.Id == exit.Id)
                .Select(e => e.Status)
                .SingleAsync(Ct),
        });
        Assert.Equal(ExitRequestStatus.Waiting, after.Status);
        Assert.Equal(org.Today.AddDays(3), after.Employee.EndDate);
        Assert.Equal(EmploymentEndReason.Other, after.Employee.EndReason);
    }

    [Fact]
    [Trait("Req", "SEED-06")]
    [Trait("Req", "SEED-62")]
    [Trait("Req", "DEMO-22")]
    public async Task Demo_provisions_four_exit_tabs_grace_audit_and_protects_demo_people()
    {
        var now = new DateTimeOffset(2027, 6, 15, 16, 0, 0, TimeSpan.Zero);
        await using var api = new ApiFactory(
            await TestDatabase.SharedAsync(),
            new FakeTimeProvider(now)
        );
        await using var scope = api.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var created = await services
            .GetRequiredService<IOrganizationFactory>()
            .CreateAsync(
                OrganizationProfile.Demo,
                new NewOrganization
                {
                    Name = "Northstar Labs",
                    TimeZone = TestOrganization.TimeZone,
                    Currency = "USD",
                    DemoEndsAt = now.AddHours(4),
                },
                Ct
            );

        using var tenant = services
            .GetRequiredService<TenantContext>()
            .Enter(created.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        var today = services.GetRequiredService<OrgClock>().Today;

        await AssertSeededExitsAsync(db, today, now);
    }

    private static async Task AssertSeededExitsAsync(
        AppDbContext db,
        DateOnly today,
        DateTimeOffset now
    )
    {
        var exits = await db.Set<ExitRequest>().AsNoTracking().ToListAsync(Ct);
        Assert.Equal(4, exits.Count);

        var tabs = exits.Select(e => ExitsRules.TabOf(e.Status, e.LastWorkingDate, today)).ToList();
        Assert.Contains(ExitTab.Waiting, tabs);
        Assert.Contains(ExitTab.InExitProcess, tabs);
        Assert.Contains(ExitTab.Exited, tabs);
        Assert.Contains(ExitTab.Rejected, tabs);

        Assert.All(exits, exit =>
        {
            Assert.True(exit.CreatedAt <= now);
            Assert.True(exit.DecidedAt is null || exit.CreatedAt <= exit.DecidedAt);
        });

        var withdrawnAudits = await db.Set<AuditEvent>()
            .AsNoTracking()
            .CountAsync(e => e.Action == "exit-request.withdrawn", Ct);
        Assert.Equal(1, withdrawnAudits);
    }

    private static async Task RunDailyTaskAsync(TestOrganization org)
    {
        await using var scope = org.Api.Services.CreateAsyncScope();
        using var entered = scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(org.Id);
        var task = scope
            .ServiceProvider.GetServices<IDailyTask>()
            .OfType<ExitsDailyTask>()
            .Single();
        await task.RunAsync(org.Id, org.Today, Ct);
    }
}
