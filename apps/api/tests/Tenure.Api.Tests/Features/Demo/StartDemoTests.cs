using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Demo;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Identity.Sessions;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Demo;

/// <summary><c>POST /api/v1/demo</c> and <c>GET /api/v1/demo</c> (09-demo.md §2.3, DEMO-01 to DEMO-15).</summary>
[Trait("Kind", "Integration")]
public sealed class StartDemoTests(DemoApi demo) : IClassFixture<DemoApi>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-02")]
    [Trait("Req", "DEMO-10")]
    [Trait("Req", "SEC-38")]
    public async Task A_start_creates_the_story_and_signs_in_as_the_HR_Admin()
    {
        var (browser, started) = await demo.StartAsync();

        Assert.Equal(demo.Clock.GetUtcNow().AddHours(4), started.ExpiresAt);
        Assert.Equal(
            [DemoPersonKey.HrAdmin, DemoPersonKey.TeamLead, DemoPersonKey.Contributor],
            started.People.Select(p => p.Person)
        );
        Assert.Equal(
            ["Lina Haddad", "Mateo Fernández", "Amara Okafor"],
            started.People.Select(p => p.Name),
            StringComparer.Ordinal
        );
        Assert.Equal(
            [AccountKind.Admin, AccountKind.Employee, AccountKind.Employee],
            started.People.Select(p => p.AccountKind)
        );
        foreach (var person in started.People)
        {
            using var picture = await browser.GetAsync(person.PictureUrl, Ct);
            Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
            Assert.Equal("image/jpeg", picture.Content.Headers.ContentType?.MediaType);
        }
        Assert.Equal(41, started.Counts.People);
        Assert.Equal(6, started.Counts.Departments);
        Assert.True(started.Counts.WaitingForDecision > 0);
        Assert.True(started.Counts.AttendanceDays > 0);

        var session = await browser.GetFromJsonAsync<GetSession.Response>(
            "/api/v1/session",
            DemoApi.Json,
            Ct
        );
        Assert.True(session!.Organization.IsDemo);
        Assert.Equal(DemoPerson.HrAdmin, session.Organization.DemoPerson);
        Assert.Equal(started.ExpiresAt, session.Organization.DemoEndsAt);
        Assert.Equal("Northstar Labs", session.Organization.Name);
        Assert.Equal("Europe/Berlin", session.Organization.TimeZone);

        var current = await browser.GetFromJsonAsync<GetDemo.Response>(
            "/api/v1/demo",
            DemoApi.Json,
            Ct
        );
        Assert.Equal(DemoPersonKey.HrAdmin, current!.CurrentPerson);
        Assert.Equal(DemoBudget.Changes, current.ChangesLeft);
        Assert.Equal(started.ExpiresAt, current.ExpiresAt);
    }

    [Fact]
    [Trait("Req", "DASH-16")]
    public async Task Entering_a_demo_records_a_sign_in_of_the_person()
    {
        var (browser, _) = await demo.StartAsync();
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
        var events = await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<SignInEvent>()
            .AsNoTracking()
            .Where(e => e.AccountId == organization.DemoAdminId)
            .CountAsync(Ct);
        Assert.True(events >= 1);
    }

    [Fact]
    [Trait("Req", "DEMO-03")]
    public async Task The_same_key_answers_the_same_organization_again()
    {
        var key = Guid.NewGuid();
        var browser = demo.Browser();
        using var first = await DemoApi.PostStartAsync(browser, key);
        var before = (await demo.DemoOrganizationsAsync()).Count;

        var other = demo.Browser();
        using var again = await DemoApi.PostStartAsync(other, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(before, (await demo.DemoOrganizationsAsync()).Count);
        var a = await first.Content.ReadFromJsonAsync<DemoStartResponse>(DemoApi.Json, Ct);
        var b = await again.Content.ReadFromJsonAsync<DemoStartResponse>(DemoApi.Json, Ct);
        Assert.Equal(a!.ExpiresAt, b!.ExpiresAt);
        // The replay signs the second browser in to the same organization.
        var session = await other.GetFromJsonAsync<GetSession.Response>(
            "/api/v1/session",
            DemoApi.Json,
            Ct
        );
        Assert.Equal(DemoPerson.HrAdmin, session!.Organization.DemoPerson);
    }

    [Fact]
    [Trait("Req", "DEMO-03")]
    public async Task A_key_whose_demo_has_ended_is_not_resumed()
    {
        var key = Guid.NewGuid();
        await demo.CreateDemoAsync(demo.Clock.GetUtcNow().AddMinutes(-1), key);

        using var response = await DemoApi.PostStartAsync(demo.Browser(), key);

        await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "demo.expired");
    }

    [Theory]
    [Trait("Req", "DEMO-03")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-uuid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task A_start_without_a_valid_key_is_refused(string? key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/demo")
        {
            Content = JsonContent.Create(new { }),
        };
        if (key is not null)
        {
            request.Headers.TryAddWithoutValidation(StartDemo.IdempotencyHeader, key);
        }

        using var response = await demo.Browser().SendAsync(request, Ct);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Theory]
    [Trait("Req", "DEMO-05")]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData(null)]
    public async Task An_unknown_or_missing_time_zone_becomes_UTC(string? zone)
    {
        var browser = demo.Browser();
        using var response = await DemoApi.PostStartAsync(browser, timeZone: zone);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var session = await browser.GetFromJsonAsync<GetSession.Response>(
            "/api/v1/session",
            DemoApi.Json,
            Ct
        );
        Assert.Equal("UTC", session!.Organization.TimeZone);
    }

    [Fact]
    [Trait("Req", "DEMO-50")]
    public async Task An_address_gets_three_starts_an_hour()
    {
        var browser = demo.Browser();
        for (var i = 0; i < 3; i++)
        {
            using var allowed = await DemoApi.PostStartAsync(browser);
            Assert.Equal(HttpStatusCode.Created, allowed.StatusCode);
        }

        using var refused = await DemoApi.PostStartAsync(browser);

        var problem = await Problems.AssertAsync(
            refused,
            HttpStatusCode.TooManyRequests,
            "demo.address_limit"
        );
        // The three starts were made at the same instant, so the first leaves in an hour.
        Assert.Equal(TimeSpan.FromHours(1), refused.Headers.RetryAfter!.Delta);
        Assert.Equal(
            "You can start another in 60 minutes.",
            problem.GetProperty("detail").GetString()
        );
    }

    [Fact]
    [Trait("Req", "DEMO-33")]
    public async Task Without_a_demo_session_there_is_no_demo_to_describe()
    {
        using var anonymous = await demo.Browser().GetAsync("/api/v1/demo", Ct);
        await Problems.AssertAsync(anonymous, HttpStatusCode.NotFound, "common.not_found");

        var organization = await TestOrganization.CreateAsync(demo.Api, Ct);
        var admin = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var real = await admin.GetAsync("/api/v1/demo", Ct);
        await Problems.AssertAsync(real, HttpStatusCode.NotFound, "common.not_found");
    }
}
