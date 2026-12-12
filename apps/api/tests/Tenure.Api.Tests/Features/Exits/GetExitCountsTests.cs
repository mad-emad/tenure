using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Exits;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Exits.Requests;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Integration")]
public sealed class GetExitCountsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "EXIT-32")]
    public async Task Each_tab_count_equals_its_list_total_under_the_same_filters()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var decider = await org.AddPersonAsync(Ct, "Second Admin", admin: true);
        var past = org.Today.AddDays(-2);
        var people = new List<TestPerson>();
        foreach (var name in new[] { "Wren Waiting", "Ivo Leaving", "Ezra Exited", "Remy Staying" })
        {
            people.Add(await org.AddPersonAsync(Ct, name, joiningDate: org.Today.AddDays(-60)));
        }

        var now = org.Api.Clock.GetUtcNow();
        await org.WriteAsync(
            (_, db) =>
            {
                ExitRequest Exit(TestPerson person, ExitKind kind, DateOnly lastDay) =>
                    new(
                        person.Id,
                        kind == ExitKind.Resignation ? person.Id : org.Admin.Id,
                        kind,
                        lastDay,
                        "Planned.",
                        discussedWithEmployee: true
                    );
                var waiting = Exit(people[0], ExitKind.Resignation, org.Today.AddDays(9));
                var leaving = Exit(people[1], ExitKind.Termination, org.Today.AddDays(9));
                leaving.Approve(decider.Id, now, org.Today, null);
                var exited = Exit(people[2], ExitKind.Resignation, past);
                exited.Approve(decider.Id, now, past, null);
                var rejected = Exit(people[3], ExitKind.Termination, org.Today.AddDays(9));
                rejected.Reject(decider.Id, now, "Staying on.");
                db.AddRange(waiting, leaving, exited, rejected);
                return Task.CompletedTask;
            },
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        Assert.Equal(
            new GetExitCounts.Response(1, 1, 1, 1),
            await AssertCountsMatchListsAsync(admin, "")
        );
        Assert.Equal(
            new GetExitCounts.Response(0, 1, 0, 1),
            await AssertCountsMatchListsAsync(admin, "kind=termination")
        );
        Assert.Equal(
            new GetExitCounts.Response(0, 0, 1, 0),
            await AssertCountsMatchListsAsync(admin, "q=Ezra")
        );
    }

    private static async Task<GetExitCounts.Response> AssertCountsMatchListsAsync(
        HttpClient admin,
        string filter
    )
    {
        var counts = (
            await admin.GetFromJsonAsync<GetExitCounts.Response>(
                $"/api/v1/exits/counts?{filter}",
                ExitsTestData.Json,
                Ct
            )
        )!;
        int[] totals =
        [
            await TotalAsync(admin, ExitTab.Waiting, filter),
            await TotalAsync(admin, ExitTab.InExitProcess, filter),
            await TotalAsync(admin, ExitTab.Exited, filter),
            await TotalAsync(admin, ExitTab.Rejected, filter),
        ];
        int[] counted = [counts.Waiting, counts.InExitProcess, counts.Exited, counts.Rejected];
        Assert.Equal(totals, counted);
        return counts;
    }

    private static async Task<int> TotalAsync(HttpClient admin, ExitTab tab, string filter)
    {
        var tabName = char.ToLowerInvariant(tab.ToString()[0]) + tab.ToString()[1..];
        var page = await admin.GetFromJsonAsync<PagedResponse<ListExits.Item>>(
            $"/api/v1/exits?tab={tabName}&{filter}",
            ExitsTestData.Json,
            Ct
        );
        return page!.Total;
    }
}
