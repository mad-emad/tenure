using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Email;
using Tenure.Api.Features.Identity;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Identity;

/// <summary>Reset and invitation links, and changing one's own password (04-security.md SEC-18 to SEC-25, SEC-87).</summary>
[Trait("Kind", "Integration")]
public sealed partial class LinkTests(TestHost host)
{
    private const string NewPassword = "a brand new passphrase";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-23")]
    public async Task Reset_request_mails_a_link_that_works_once()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        using var client = AuthedClient.Anonymous(organization.Api);

        using var requested = await client.PostAsJsonAsync(
            "/api/v1/password-resets",
            new { email = person.Email },
            Ct
        );
        await RunOutboxAsync(organization.Api);
        var token = TokenIn(Assert.Single(organization.Api.Mail.To(person.Email)).TextBody ?? "");
        using var completed = await CompleteResetAsync(client, token);
        using var again = await CompleteResetAsync(client, token);

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
        await Problems.AssertAsync(again, HttpStatusCode.BadRequest, "identity.link_invalid");
        using var signedIn = await AuthedClient.ForAsync(person.WithPassword(NewPassword), Ct);
    }

    [Fact]
    [Trait("Req", "SEC-23")]
    public async Task Reset_request_for_an_unknown_email_answers_the_same_and_sends_nothing()
    {
        var api = await host.ApiAsync();
        using var client = AuthedClient.Anonymous(api);
        var email = $"nobody.{Guid.NewGuid():N}@example.test";

        using var response = await client.PostAsJsonAsync(
            "/api/v1/password-resets",
            new { email },
            Ct
        );
        await RunOutboxAsync(api);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(api.Mail.To(email));
    }

    [Fact]
    [Trait("Req", "SEC-19")]
    [Trait("Req", "TEST-30")]
    public async Task A_link_completed_twice_at_once_works_exactly_once()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        var token = await IssueAsync(
            organization,
            person,
            TokenPurpose.PasswordReset,
            organization.Api.Clock.GetUtcNow()
        );
        using var first = AuthedClient.Anonymous(organization.Api);
        using var second = AuthedClient.Anonymous(organization.Api);

        var responses = await Task.WhenAll(
            CompleteResetAsync(first, token),
            CompleteResetAsync(second, token)
        );

        try
        {
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
            await Problems.AssertAsync(
                Assert.Single(responses, r => r.StatusCode != HttpStatusCode.NoContent),
                HttpStatusCode.BadRequest,
                "identity.link_invalid"
            );
            var resets = await organization.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .CountAsync(
                        e => e.EntityId == person.Id && e.Action == "employee.password-reset",
                        Ct
                    )
            );
            Assert.Equal(1, resets);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    [Trait("Req", "SEC-24")]
    public async Task Expired_reset_link_is_refused()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        var token = await IssueAsync(
            organization,
            person,
            TokenPurpose.PasswordReset,
            organization.Api.Clock.GetUtcNow() - AccountToken.PasswordResetLifetime
        );
        using var client = AuthedClient.Anonymous(organization.Api);

        using var response = await CompleteResetAsync(client, token);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "identity.link_invalid");
    }

    [Fact]
    [Trait("Req", "SEC-87")]
    public async Task Invitation_preview_names_the_person_and_changes_nothing_then_acceptance_activates()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var invited = await organization.AddPersonAsync(Ct, name: "Ivy Invited", activated: false);
        Assert.Null(
            await organization.ReadAsync(db =>
                db.Set<Account>()
                    .Where(a => a.Id == invited.Id)
                    .Select(a => a.PasswordHash)
                    .SingleAsync(Ct)
            )
        );
        var token = await IssueAsync(
            organization,
            invited,
            TokenPurpose.Invitation,
            organization.Api.Clock.GetUtcNow()
        );
        using var client = AuthedClient.Anonymous(organization.Api);

        using var preview = await client.PostAsJsonAsync(
            "/api/v1/invitations/preview",
            new { token },
            Ct
        );
        var body = await preview.Content.ReadFromJsonAsync<JsonElement>(Ct);
        using var accepted = await client.PostAsJsonAsync(
            "/api/v1/invitations/accept",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["token"] = token,
                ["password"] = NewPassword,
            },
            Ct
        );
        using var previewAfter = await client.PostAsJsonAsync(
            "/api/v1/invitations/preview",
            new { token },
            Ct
        );

        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal("Ivy Invited", body.GetProperty("displayName").GetString());
        Assert.StartsWith(
            "Organization ",
            body.GetProperty("organizationName").GetString(),
            StringComparison.Ordinal
        );
        Assert.Equal(2, body.EnumerateObject().Count());
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        await Problems.AssertAsync(
            previewAfter,
            HttpStatusCode.BadRequest,
            "identity.link_invalid"
        );
        using var signedIn = await AuthedClient.ForAsync(invited.WithPassword(NewPassword), Ct);
    }

    [Fact]
    [Trait("Req", "SEC-18")]
    public async Task Changing_ones_own_password_needs_the_current_one()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(person, Ct);

        using var wrong = await client.PutAsJsonAsync(
            "/api/v1/me/password",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["currentPassword"] = "not the password",
                ["newPassword"] = NewPassword,
            },
            Ct
        );
        using var changed = await client.PutAsJsonAsync(
            "/api/v1/me/password",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["currentPassword"] = person.Password,
                ["newPassword"] = NewPassword,
            },
            Ct
        );
        using var stillSignedIn = await client.GetAsync("/api/v1/session", Ct);

        var problem = await Problems.AssertAsync(
            wrong,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("currentPassword", out _));
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.OK, stillSignedIn.StatusCode);
        using var withNew = await AuthedClient.ForAsync(person.WithPassword(NewPassword), Ct);
    }

    [Fact]
    [Trait("Req", "HOST-59")]
    public async Task Reset_link_command_issues_a_working_link_and_audits_it()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await organization.AddPersonAsync(Ct);

        var (exit, printed) = await ConsoleCapture.RunAsync(async () =>
        {
            await using var scope = organization.Api.Services.CreateAsyncScope();
            return await ResetLinkCommand.IssueAsync(scope.ServiceProvider, person.Email, Ct);
        });

        Assert.Equal(0, exit);
        var link = Assert.Single(printed.Split('\n').Select(l => l.Trim()), l =>
            l.StartsWith("http://localhost/reset-password#token=", StringComparison.Ordinal)
        );
        using var client = AuthedClient.Anonymous(organization.Api);
        using var completed = await CompleteResetAsync(client, TokenIn(link));
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
        var notes = await organization.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == person.Id)
                .Select(e => e.Note)
                .ToListAsync(Ct)
        );
        Assert.Contains(
            "Password reset link issued from the server console",
            notes,
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "HOST-59")]
    public async Task Reset_link_command_refuses_an_unknown_email()
    {
        var api = await host.ApiAsync();

        var (exit, _) = await ConsoleCapture.RunAsync(async () =>
        {
            await using var scope = api.Services.CreateAsyncScope();
            return await ResetLinkCommand.IssueAsync(
                scope.ServiceProvider,
                $"nobody.{Guid.NewGuid():N}@example.test",
                Ct
            );
        });

        Assert.Equal(ResetLinkCommand.Refused, exit);
    }

    private static Task<HttpResponseMessage> CompleteResetAsync(HttpClient client, string token) =>
        client.PostAsJsonAsync(
            "/api/v1/password-resets/complete",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["token"] = token,
                ["newPassword"] = NewPassword,
            },
            Ct
        );

    private static async Task<string> IssueAsync(
        TestOrganization organization,
        TestPerson person,
        TokenPurpose purpose,
        DateTimeOffset issuedAt
    )
    {
        var token = "";
        await organization.WriteAsync(
            async (_, db) =>
            {
                var account = await db.Set<Account>().SingleAsync(a => a.Id == person.Id, Ct);
                token = (await AccountTokens.IssueAsync(db, account, purpose, issuedAt, Ct)).Token;
            },
            Ct
        );
        return token;
    }

    private static Task RunOutboxAsync(ApiFactory api) =>
        api.Services.GetRequiredService<EmailOutbox>().RunPendingAsync(Ct);

    private static string TokenIn(string text) => TokenPattern().Match(text).Groups["token"].Value;

    [GeneratedRegex(
        "#token=(?<token>[A-Za-z0-9_-]+)",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex TokenPattern();
}
