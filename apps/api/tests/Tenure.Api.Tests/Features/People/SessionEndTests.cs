using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The People changes that end the person's sessions at once (04-security.md SEC-12): the
/// account kind, the compensation permission and the sign-in email changed by an Admin,
/// directly or by import. Each test proves the cookie worked before the change.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class SessionEndTests(TestHost host)
{
    private const string Session = "/api/v1/session";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task Changing_the_account_kind_ends_the_persons_sessions()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);

        await AssertSessionEndsAsync(org, sam, admin =>
            admin.PutAsJsonAsync($"{Employees}/{sam.Id}/account-kind", new { kind = "admin" }, Ct)
        );
    }

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task Granting_the_compensation_permission_ends_the_persons_sessions()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);

        await AssertSessionEndsAsync(org, bo, admin =>
            admin.PutAsJsonAsync(
                $"{Employees}/{bo.Id}/compensation-permission",
                new { holds = true },
                Ct
            )
        );
    }

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task Revoking_the_compensation_permission_ends_the_persons_sessions()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true, compensation: true);

        await AssertSessionEndsAsync(org, bo, admin =>
            admin.PutAsJsonAsync(
                $"{Employees}/{bo.Id}/compensation-permission",
                new { holds = false },
                Ct
            )
        );
    }

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task An_admin_changing_the_work_email_ends_the_persons_sessions()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);

        await AssertSessionEndsAsync(org, sam, admin =>
            admin.PutAsJsonAsync(
                $"{Employees}/{sam.Id}/work-email",
                new { workEmail = $"sam.{Guid.NewGuid():N}@example.test" },
                Ct
            )
        );
    }

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task Changing_the_work_email_stops_an_invitation_sent_to_the_old_address()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var ivy = await org.AddPersonAsync(Ct, name: "Ivy Invited", activated: false);
        var token = "";
        await org.WriteAsync(
            async (_, db) =>
            {
                var account = await db.Set<Account>().SingleAsync(a => a.Id == ivy.Id, Ct);
                token = (
                    await AccountTokens.IssueAsync(
                        db,
                        account,
                        TokenPurpose.Invitation,
                        org.Api.Clock.GetUtcNow(),
                        Ct
                    )
                ).Token;
            },
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var changed = await admin.PutAsJsonAsync(
            $"{Employees}/{ivy.Id}/work-email",
            new { workEmail = $"ivy.{Guid.NewGuid():N}@example.test" },
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        using var anonymous = AuthedClient.Anonymous(org.Api);

        using var accepted = await anonymous.PostAsJsonAsync(
            "/api/v1/invitations/accept",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["token"] = token,
                ["password"] = "a long and new passphrase 42",
            },
            Ct
        );

        await Problems.AssertAsync(accepted, HttpStatusCode.BadRequest, "identity.link_invalid");
    }

    [Fact]
    [Trait("Req", "SEC-12")]
    public async Task An_import_changing_the_work_email_ends_the_persons_sessions()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddShiftAsync(Ct);
        var sam = await org.AddPersonAsync(Ct);
        var number = (await org.EmployeeAsync(sam.Id)).EmployeeNumber;
        string[][] rows =
        [
            [number, "", $"sam.{Guid.NewGuid():N}@example.test", "", "", "", ""],
        ];

        await AssertSessionEndsAsync(org, sam, admin =>
            admin.PostAsync("/api/v1/employee-imports", EmployeeImportTests.Workbook(rows), Ct)
        );
    }

    private static async Task AssertSessionEndsAsync(
        TestOrganization org,
        TestPerson person,
        Func<HttpClient, Task<HttpResponseMessage>> change
    )
    {
        using var session = await AuthedClient.ForAsync(person, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var before = await session.GetAsync(Session, Ct);

        using var changed = await change(admin);
        using var after = await session.GetAsync(Session, Ct);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.True(changed.IsSuccessStatusCode, $"the change answered {changed.StatusCode}");
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }
}
