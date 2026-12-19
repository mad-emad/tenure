using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Dashboard;
using Tenure.Api.Features.Demo;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Expenses.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Identity.Sessions;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>
/// The story every visitor gets (09-demo.md §2.2, §5.15; 07-testing.md, Demo row): what each of
/// the three people finds, the counts of the provisioning checklist, and the same story twice.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class DemoStoryTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-15")]
    public async Task Each_of_the_three_people_finds_their_part_of_the_story()
    {
        var (browser, _) = await demo.StartAsync();

        // Lina, the HR Admin: the organization's waiting decisions and her report's expense.
        var dashboard = await GetAsync<GetDashboard.Response>(browser, "/api/v1/dashboard");
        Assert.Equal(
            new GetDashboard.WaitingDecisions(
                LeaveRequests: 3,
                AttendanceCorrections: 2,
                ExpenseRequests: 4,
                ExpensesToPay: 2,
                Loans: 1,
                Documents: 3,
                Exits: 1
            ),
            dashboard.Waiting
        );
        var lina = await GetAsync<GetMyHome.Response>(browser, "/api/v1/me/home");
        Assert.Equal(1, lina.WaitingForYou);

        // Mateo, the team lead: Amara's leave request and correction, and Diego's expense.
        await SwitchAsync(browser, DemoPersonKey.TeamLead);
        var waiting = await GetAsync<PagedResponse<ListTeamWaiting.Item>>(
            browser,
            "/api/v1/team/waiting"
        );
        Assert.Equal(
            ["Amara Okafor", "Amara Okafor", "Diego"],
            waiting
                .Items.Select(i =>
                    i.Employee.Name.StartsWith("Diego", StringComparison.Ordinal)
                        ? "Diego"
                        : i.Employee.Name
                )
                .Order(StringComparer.Ordinal),
            StringComparer.Ordinal
        );
        Assert.Equal(
            [RequestKind.LeaveRequest, RequestKind.AttendanceCorrection],
            waiting
                .Items.Where(i =>
                    string.Equals(i.Employee.Name, "Amara Okafor", StringComparison.Ordinal)
                )
                .Select(i => i.Request.Kind)
                .Order()
        );

        // Amara, the contributor: her own leave request waits, and nothing waits for her.
        await SwitchAsync(browser, DemoPersonKey.Contributor);
        var amara = await GetAsync<GetMyHome.Response>(browser, "/api/v1/me/home");
        Assert.Null(amara.WaitingForYou);
        Assert.Contains(amara.MyRequests, r => r.Kind == RequestKind.LeaveRequest);
    }

    [Fact]
    [Trait("Req", "DEMO-08")]
    public async Task The_story_has_the_counts_of_the_provisioning_checklist()
    {
        var organizationId = await demo.CreateDemoAsync(demo.Clock.GetUtcNow().AddHours(4));
        await using var scope = demo.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organizationId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // The numbers of the checklist in apps/web/src/features/demo/checklist.ts (09-demo.md §2.2).
        Assert.Equal(2, await db.Set<Company>().CountAsync(Ct));
        Assert.Equal(6, await db.Set<Department>().CountAsync(Ct));
        Assert.Equal(41, await db.Set<Employee>().CountAsync(Ct));
        Assert.Equal(2, await db.Set<Shift>().CountAsync(Ct));
        Assert.Equal(10, await db.Set<Holiday>().Select(h => h.Date).Distinct().CountAsync(Ct));
        Assert.Equal(40, await db.Set<LeaveRequest>().CountAsync(Ct));
        Assert.Equal(6, await db.Set<Loan>().CountAsync(Ct));
        Assert.Equal(25, await db.Set<ExpenseRequest>().CountAsync(Ct));
        Assert.Equal(55, await db.Set<Asset>().CountAsync(Ct));
        Assert.Equal(81, await db.Set<EmployeeDocument>().CountAsync(Ct));
        Assert.Equal(5, await db.Set<Candidate>().CountAsync(Ct));
        Assert.Equal(4, await db.Set<ExitRequest>().CountAsync(Ct));
        Assert.Equal(8, await db.Set<Announcement>().CountAsync(Ct));
        Assert.Equal(30, await db.Set<Tenure.Api.Features.Praise.Domain.Praise>().CountAsync(Ct));
    }

    [Fact]
    [Trait("Req", "DEMO-60")]
    public async Task Two_demos_in_a_row_tell_the_same_story()
    {
        var (_, first) = await demo.StartAsync();
        var (_, second) = await demo.StartAsync();

        Assert.Equal(first.Counts, second.Counts);
        // The same people and words; each demo holds its own copy of their pictures.
        Assert.Equal(
            first.People.Select(p => p with { PictureUrl = null }),
            second.People.Select(p => p with { PictureUrl = null })
        );
        Assert.Equal(
            6,
            first
                .People.Concat(second.People)
                .Select(p => p.PictureUrl)
                .Distinct(StringComparer.Ordinal)
                .Count()
        );
        Assert.Equal(14, first.Counts.WaitingForDecision);
    }

    private static async Task<T> GetAsync<T>(HttpClient browser, string path)
    {
        using var response = await browser.GetAsync(path, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>(DemoApi.Json, Ct))!;
    }

    private static async Task SwitchAsync(HttpClient browser, DemoPersonKey person)
    {
        using var response = await browser.PostAsJsonAsync(
            "/api/v1/demo/switch",
            new { person },
            DemoApi.Json,
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var session = await browser.GetFromJsonAsync<GetSession.Response>(
            "/api/v1/session",
            DemoApi.Json,
            Ct
        );
        Assert.NotNull(session!.Organization.DemoPerson);
    }
}
