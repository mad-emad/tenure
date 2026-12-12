using System.Net;
using Tenure.Api.Features.Demo;
using Tenure.Api.Features.Identity.Sessions;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary><c>POST /api/v1/demo/switch</c> (09-demo.md DEMO-28, 04-security.md SEC-39).</summary>
[Trait("Kind", "Integration")]
public sealed class SwitchDemoPersonTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-28")]
    [Trait("Req", "SEC-39")]
    public async Task A_switch_moves_between_the_three_people_of_the_same_organization()
    {
        var (browser, _) = await demo.StartAsync();
        await demo.StartAsync(); // another demo, whose people must never be reached
        var admin = await SessionAsync(browser);
        var organization = (await demo.DemoOrganizationsAsync()).Single(o =>
            o.DemoAdminId == admin.User.Id
        );

        var expected = new Dictionary<DemoPersonKey, (Guid? Id, DemoPerson Person)>
        {
            [DemoPersonKey.TeamLead] = (organization.DemoTeamLeadId, DemoPerson.TeamLead),
            [DemoPersonKey.Contributor] = (organization.DemoContributorId, DemoPerson.Contributor),
            [DemoPersonKey.HrAdmin] = (organization.DemoAdminId, DemoPerson.HrAdmin),
        };
        foreach (var (key, (id, person)) in expected)
        {
            using var response = await browser.PostAsJsonAsync(
                "/api/v1/demo/switch",
                new { person = key },
                DemoApi.Json,
                Ct
            );
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            var session = await SessionAsync(browser);
            Assert.Equal(id, session.User.Id);
            Assert.Equal(person, session.Organization.DemoPerson);
            var current = await browser.GetFromJsonAsync<GetDemo.Response>(
                "/api/v1/demo",
                DemoApi.Json,
                Ct
            );
            Assert.Equal(key, current!.CurrentPerson);
        }
    }

    [Fact]
    [Trait("Req", "SEC-39")]
    public async Task Only_a_demo_session_can_switch()
    {
        using var anonymous = await demo.Browser()
            .PostAsJsonAsync("/api/v1/demo/switch", new { person = "teamLead" }, Ct);
        await Problems.AssertAsync(
            anonymous,
            HttpStatusCode.Unauthorized,
            "common.unauthenticated"
        );

        var organization = await TestOrganization.CreateAsync(demo.Api, Ct);
        var admin = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var real = await admin.PostAsJsonAsync(
            "/api/v1/demo/switch",
            new { person = "teamLead" },
            Ct
        );
        await Problems.AssertAsync(real, HttpStatusCode.Forbidden, "demo.only");
    }

    [Theory]
    [Trait("Req", "SEC-39")]
    [InlineData("{\"person\":\"ceo\"}")]
    [InlineData("{}")]
    public async Task A_switch_names_one_of_the_three_people(string body)
    {
        var (browser, _) = await demo.StartAsync();

        using var response = await browser.PostAsync(
            "/api/v1/demo/switch",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
            Ct
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<GetSession.Response> SessionAsync(HttpClient browser) =>
        (await browser.GetFromJsonAsync<GetSession.Response>("/api/v1/session", DemoApi.Json, Ct))!;
}
