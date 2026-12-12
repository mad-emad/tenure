using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Demo;
using Tenure.Api.Features.Identity.Sessions;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary>The per-minute limit on demo writes (09-demo.md DEMO-53).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoWriteRateTests(SlowWritesDemoApi demo) : IClassFixture<SlowWritesDemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-53")]
    public async Task A_demo_organization_makes_a_limited_number_of_writes_a_minute()
    {
        var (browser, _) = await demo.StartAsync();
        for (var i = 0; i < SlowWritesDemoApi.PerMinute; i++)
        {
            using var allowed = await Switch(browser);
            Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        }

        using var refused = await Switch(browser);

        await Problems.AssertAsync(refused, HttpStatusCode.TooManyRequests, "demo.rate_limited");
        Assert.NotNull(refused.Headers.RetryAfter?.Delta);
        // Reads are not writes.
        using var read = await browser.GetAsync("/api/v1/demo", Ct);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    [Trait("Req", "DEMO-53")]
    public async Task Each_demo_organization_has_its_own_minute()
    {
        var (first, _) = await demo.StartAsync();
        var (second, _) = await demo.StartAsync();
        for (var i = 0; i < SlowWritesDemoApi.PerMinute; i++)
        {
            using var used = await Switch(first);
        }

        using var other = await Switch(second);

        Assert.Equal(HttpStatusCode.NoContent, other.StatusCode);
    }

    private static Task<HttpResponseMessage> Switch(HttpClient browser) =>
        browser.PostAsJsonAsync("/api/v1/demo/switch", new { person = "teamLead" }, Ct);
}

/// <summary>The lifetime change budget of a demo organization (09-demo.md DEMO-54).</summary>
[Trait("Kind", "Integration")]
public sealed class DemoChangeBudgetTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-54")]
    public async Task Only_successful_writes_use_the_budget()
    {
        var (browser, _) = await demo.StartAsync();

        using var created = await browser.PostAsJsonAsync(
            "/api/v1/departments",
            new { name = "Research" },
            Ct
        );
        using var invalid = await browser.PostAsJsonAsync(
            "/api/v1/departments",
            new { name = "" },
            Ct
        );
        using var switched = await browser.PostAsJsonAsync(
            "/api/v1/demo/switch",
            new { person = "hrAdmin" },
            Ct
        );

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, switched.StatusCode);
        Assert.Equal(DemoBudget.Changes - 1, await ChangesLeftAsync(browser));
    }

    [Fact]
    [Trait("Req", "DEMO-54")]
    public async Task A_used_budget_refuses_writes_but_not_the_switch_or_start_over()
    {
        var (browser, _) = await demo.StartAsync();
        await UseBudgetAsync(browser);

        using var refused = await browser.PostAsJsonAsync(
            "/api/v1/departments",
            new { name = "Research" },
            Ct
        );
        using var switched = await browser.PostAsJsonAsync(
            "/api/v1/demo/switch",
            new { person = "contributor" },
            Ct
        );
        using var signedOut = await browser.DeleteAsync("/api/v1/session", Ct);

        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "demo.change_budget_used");
        Assert.Equal(HttpStatusCode.NoContent, switched.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, signedOut.StatusCode);
    }

    [Fact]
    [Trait("Req", "DEMO-54")]
    public async Task Start_over_is_not_counted_against_a_used_budget()
    {
        var (browser, _) = await demo.StartAsync();
        await UseBudgetAsync(browser);

        using var response = await DemoApi.PostStartAsync(browser, path: "/api/v1/demo/start-over");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(DemoBudget.Changes, await ChangesLeftAsync(browser));
    }

    private static async Task<int> ChangesLeftAsync(HttpClient browser) =>
        (
            await browser.GetFromJsonAsync<GetDemo.Response>("/api/v1/demo", DemoApi.Json, Ct)
        )!.ChangesLeft;

    private async Task UseBudgetAsync(HttpClient browser)
    {
        var session = await browser.GetFromJsonAsync<GetSession.Response>(
            "/api/v1/session",
            DemoApi.Json,
            Ct
        );
        var organization = (await demo.DemoOrganizationsAsync()).Single(o =>
            o.DemoAdminId == session!.User.Id
        );
        await using var scope = demo.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var row = await db.CurrentOrganization.SingleAsync(Ct);
        db.Entry(row).Property(o => o.DemoChangesUsed).CurrentValue = DemoBudget.Changes;
        await db.SaveChangesAsync(Ct);
    }
}
