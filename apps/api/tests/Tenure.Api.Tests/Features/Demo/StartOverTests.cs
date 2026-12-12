using System.Net;
using Tenure.Api.Features.Identity.Sessions;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary><c>POST /api/v1/demo/start-over</c> (09-demo.md DEMO-31, DEMO-64).</summary>
[Trait("Kind", "Integration")]
public sealed class StartOverTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private const string Path = "/api/v1/demo/start-over";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-31")]
    public async Task Start_over_replaces_the_demo_with_a_fresh_one()
    {
        var (browser, _) = await demo.StartAsync();
        var before = await SessionAsync(browser);
        var old = (await demo.DemoOrganizationsAsync()).Single(o =>
            o.DemoAdminId == before.User.Id
        );

        using var response = await DemoApi.PostStartAsync(browser, path: Path);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var organizations = await demo.DemoOrganizationsAsync();
        Assert.DoesNotContain(organizations, o => o.Id == old.Id);
        var after = await SessionAsync(browser);
        var fresh = organizations.Single(o => o.DemoAdminId == after.User.Id);
        Assert.NotEqual(old.Id, fresh.Id);
        Assert.Equal(DemoPerson.HrAdmin, after.Organization.DemoPerson);
    }

    [Fact]
    [Trait("Req", "DEMO-64")]
    public async Task A_refused_start_over_keeps_the_current_demo()
    {
        var (browser, _) = await demo.StartAsync();
        using var second = await DemoApi.PostStartAsync(browser, path: Path);
        using var third = await DemoApi.PostStartAsync(browser, path: Path);
        Assert.Equal(HttpStatusCode.Created, third.StatusCode);
        var current = await SessionAsync(browser);

        using var refused = await DemoApi.PostStartAsync(browser, path: Path);

        await Problems.AssertAsync(refused, HttpStatusCode.TooManyRequests, "demo.address_limit");
        Assert.Contains(await demo.DemoOrganizationsAsync(), o => o.DemoAdminId == current.User.Id);
        Assert.Equal(current.User.Id, (await SessionAsync(browser)).User.Id);
    }

    [Fact]
    [Trait("Req", "SEC-10")]
    public async Task An_ended_demo_cookie_starts_a_new_demo()
    {
        var before = (await demo.DemoOrganizationsAsync()).Count;
        var browser = demo.Browser();
        using var request = new HttpRequestMessage(HttpMethod.Post, Path)
        {
            Content = JsonContent.Create(new { timeZone = "UTC" }),
        };
        request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        request.Headers.Add("Cookie", DemoTickets.EndedDemoCookie(demo.Api));

        using var response = await browser.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(before + 1, (await demo.DemoOrganizationsAsync()).Count);
    }

    [Fact]
    [Trait("Req", "DEMO-31")]
    public async Task Start_over_from_a_real_organization_deletes_nothing()
    {
        var organization = await TestOrganization.CreateAsync(demo.Api, Ct);
        var admin = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var response = await DemoApi.PostStartAsync(admin, path: Path);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        // The real organization is still there: its other people can still sign in.
        var again = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var session = await again.GetAsync("/api/v1/session", Ct);
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
    }

    private static async Task<GetSession.Response> SessionAsync(HttpClient browser) =>
        (await browser.GetFromJsonAsync<GetSession.Response>("/api/v1/session", DemoApi.Json, Ct))!;
}
