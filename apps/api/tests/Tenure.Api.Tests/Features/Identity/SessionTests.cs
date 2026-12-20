using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Hiring.Tasks;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Features.Hiring;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Identity;

/// <summary>Sign-in, the session and sign-out (04-security.md SEC-01 to SEC-13, API-75).</summary>
[Trait("Kind", "Integration")]
public sealed class SessionTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "API-75")]
    public async Task Admin_reads_their_session_with_every_capability()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await organization.AddPersonAsync(Ct, manager: organization.Admin);
        using var client = await AuthedClient.ForAsync(organization.Admin, Ct);

        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/session", Ct);

        var user = session.GetProperty("user");
        Assert.Equal(organization.Admin.Id, user.GetProperty("employeeId").GetGuid());
        Assert.Equal(organization.Admin.Email, user.GetProperty("email").GetString());
        Assert.Equal("Ada Admin", user.GetProperty("displayName").GetString());
        var org = session.GetProperty("organization");
        Assert.Equal(TestOrganization.TimeZone, org.GetProperty("timeZone").GetString());
        Assert.Equal("USD", org.GetProperty("currency").GetString());
        Assert.False(org.GetProperty("isDemo").GetBoolean());
        Assert.Equal(JsonValueKind.Null, org.GetProperty("demoPerson").ValueKind);
        var capabilities = session.GetProperty("capabilities");
        Assert.True(capabilities.GetProperty("isAdmin").GetBoolean());
        Assert.True(capabilities.GetProperty("isManager").GetBoolean());
        Assert.True(capabilities.GetProperty("hasCompensationPermission").GetBoolean());
        Assert.False(capabilities.GetProperty("hasFeedbackRequests").GetBoolean());
    }

    [Fact]
    [Trait("Req", "API-75")]
    public async Task Employee_without_reports_has_no_capability()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var employee = await organization.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(employee, Ct);

        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/session", Ct);

        var capabilities = session.GetProperty("capabilities");
        Assert.False(capabilities.GetProperty("isAdmin").GetBoolean());
        Assert.False(capabilities.GetProperty("isManager").GetBoolean());
        Assert.False(capabilities.GetProperty("hasCompensationPermission").GetBoolean());
    }

    [Fact]
    [Trait("Req", "AUTHZ-24")]
    public async Task Feedback_provider_has_feedback_requests_until_the_task_is_decided()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var provider = await organization.AddPersonAsync(Ct, "Fiona Feedback");
        using var admin = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var client = await AuthedClient.ForAsync(provider, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var task = await HiringTestData.CreateTaskAsync(
            admin,
            candidate.Id,
            organization.Today,
            organization.Today.AddDays(2),
            Ct,
            feedbackProviderId: provider.Id
        );

        Assert.True(await HasFeedbackRequestsAsync(client));

        using var recorded = await client.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/tasks/{task.Id}/feedback",
            new RecordCandidateTaskFeedback.Request
            {
                Status = CandidateTaskStatus.Passed,
                Feedback = "Clear answers.",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, recorded.StatusCode);

        Assert.False(await HasFeedbackRequestsAsync(client));
    }

    private static async Task<bool> HasFeedbackRequestsAsync(HttpClient client)
    {
        var session = await client.GetFromJsonAsync<JsonElement>("/api/v1/session", Ct);
        return session.GetProperty("capabilities").GetProperty("hasFeedbackRequests").GetBoolean();
    }

    [Fact]
    [Trait("Req", "SEC-10")]
    public async Task Anonymous_session_read_is_unauthenticated()
    {
        using var client = AuthedClient.Anonymous(await host.ApiAsync());

        using var response = await client.GetAsync("/api/v1/session", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "common.unauthenticated");
    }

    [Fact]
    [Trait("Req", "SEC-03")]
    public async Task Wrong_password_and_unknown_email_get_the_same_refusal()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = AuthedClient.Anonymous(organization.Api);

        using var wrong = await SignInAsync(client, organization.Admin.Email, "not the password");
        using var unknown = await SignInAsync(
            client,
            "nobody.at.all@example.test",
            "whatever pass"
        );

        await Problems.AssertAsync(
            wrong,
            HttpStatusCode.Unauthorized,
            "identity.invalid_credentials"
        );
        await Problems.AssertAsync(
            unknown,
            HttpStatusCode.Unauthorized,
            "identity.invalid_credentials"
        );
    }

    [Fact]
    [Trait("Req", "X-80")]
    [Trait("Req", "SEC-01")]
    public async Task The_email_is_cleaned_but_the_password_is_not()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = AuthedClient.Anonymous(organization.Api);
        var email = $" {organization.Admin.Email}\u0000\r\n";

        using var padded = await SignInAsync(client, email, $" {organization.Admin.Password}");
        using var signedIn = await SignInAsync(client, email, organization.Admin.Password);

        await Problems.AssertAsync(
            padded,
            HttpStatusCode.Unauthorized,
            "identity.invalid_credentials"
        );
        Assert.Equal(HttpStatusCode.NoContent, signedIn.StatusCode);
    }

    [Fact]
    [Trait("Req", "SEC-05")]
    public async Task Five_failures_lock_the_account()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        using var client = AuthedClient.Anonymous(organization.Api);
        for (var i = 0; i < 5; i++)
        {
            using var failed = await SignInAsync(client, person.Email, "not the password");
        }

        using var locked = await SignInAsync(client, person.Email, person.Password);

        await Problems.AssertAsync(
            locked,
            HttpStatusCode.Unauthorized,
            "identity.invalid_credentials"
        );
    }

    [Fact]
    [Trait("Req", "SEC-04")]
    public async Task Suspended_and_ended_people_are_told_why()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var suspended = await organization.AddPersonAsync(Ct, name: "Sue Suspended");
        var ended = await organization.AddPersonAsync(
            Ct,
            name: "Ed Ended",
            joiningDate: organization.Today.AddYears(-1)
        );
        await organization.WriteAsync(
            async (_, db) =>
            {
                var account = await db.Set<Account>().SingleAsync(a => a.Id == suspended.Id, Ct);
                account.SuspendAccess(organization.Api.Clock.GetUtcNow());
                var employee = await db.Set<Employee>().SingleAsync(e => e.Id == ended.Id, Ct);
                employee.EndEmployment(
                    organization.Today.AddDays(-1),
                    EmploymentEndReason.Resigned
                );
            },
            Ct
        );
        using var client = AuthedClient.Anonymous(organization.Api);

        using var refusedSuspended = await SignInAsync(client, suspended.Email, suspended.Password);
        using var refusedEnded = await SignInAsync(client, ended.Email, ended.Password);

        await Problems.AssertAsync(
            refusedSuspended,
            HttpStatusCode.Forbidden,
            "identity.access_suspended"
        );
        await Problems.AssertAsync(
            refusedEnded,
            HttpStatusCode.Forbidden,
            "identity.employment_ended"
        );
    }

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task Sign_out_ends_the_session_everywhere()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var first = await AuthedClient.ForAsync(organization.Admin, Ct);
        using var second = await AuthedClient.ForAsync(organization.Admin, Ct);

        using var signedOut = await first.DeleteAsync("/api/v1/session", Ct);
        using var afterwards = await second.GetAsync("/api/v1/session", Ct);

        Assert.Equal(HttpStatusCode.NoContent, signedOut.StatusCode);
        await Problems.AssertAsync(
            afterwards,
            HttpStatusCode.Unauthorized,
            "common.unauthenticated"
        );
    }

    [Fact]
    [Trait("Req", "SEC-81")]
    public async Task Sign_out_is_recorded_on_the_person()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(person, Ct);

        using var signedOut = await client.DeleteAsync("/api/v1/session", Ct);
        using var anonymous = await client.DeleteAsync("/api/v1/session", Ct);

        Assert.Equal(HttpStatusCode.NoContent, signedOut.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, anonymous.StatusCode);
        var events = await organization.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.Action == "employee.signed-out")
                .Select(e => new { e.EntityId, e.ActorId })
                .ToListAsync(Ct)
        );
        var recorded = Assert.Single(events);
        Assert.Equal(person.Id, recorded.EntityId);
        Assert.Equal(person.Id, recorded.ActorId);
    }

    [Fact]
    [Trait("Req", "SEC-13")]
    public async Task Suspending_access_ends_an_open_session()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(person, Ct);
        await organization.WriteAsync(
            async (_, db) =>
                (await db.Set<Account>().SingleAsync(a => a.Id == person.Id, Ct)).SuspendAccess(
                    organization.Api.Clock.GetUtcNow()
                ),
            Ct
        );

        using var response = await client.GetAsync("/api/v1/session", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Unauthorized, "common.unauthenticated");
    }

    [Fact]
    [Trait("Req", "SEC-08")]
    public async Task Session_cookie_is_http_only_and_same_site_lax()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var client = AuthedClient.Anonymous(organization.Api);

        using var response = await SignInAsync(
            client,
            organization.Admin.Email,
            organization.Admin.Password
        );

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
    }

    private static Task<HttpResponseMessage> SignInAsync(
        HttpClient client,
        string email,
        string password
    ) => client.PostAsJsonAsync("/api/v1/session", new { email, password }, Ct);
}
