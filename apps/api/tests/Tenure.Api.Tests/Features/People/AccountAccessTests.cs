using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

[Trait("Kind", "Integration")]
public sealed class AccountAccessTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-45")]
    public async Task Suspending_access_blocks_sign_in_until_access_is_restored()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var session = await AuthedClient.ForAsync(sam, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var suspended = await admin.PostAsync(
            $"{Employees}/{sam.Id}/suspend-access",
            null,
            Ct
        );
        using var refusedSession = await session.GetAsync("/api/v1/me/profile", Ct);
        using var twice = await admin.PostAsync($"{Employees}/{sam.Id}/suspend-access", null, Ct);
        using var restored = await admin.PostAsync(
            $"{Employees}/{sam.Id}/restore-access",
            null,
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, suspended.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refusedSession.StatusCode);
        await Problems.AssertAsync(twice, HttpStatusCode.Conflict, "common.state_changed");
        Assert.Equal(HttpStatusCode.NoContent, restored.StatusCode);
        using var again = await AuthedClient.ForAsync(sam, Ct);
        var actions = await org.ActionsAsync(sam.Id);
        Assert.Equal(
            ["employee.access-suspended", "employee.access-restored"],
            actions.Where(a => a.StartsWith("employee.access", StringComparison.Ordinal)).ToArray()
        );
    }

    [Fact]
    [Trait("Req", "PPL-86")]
    public async Task Making_an_admin_an_employee_removes_the_compensation_permission()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true, compensation: true);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var demoted = await admin.PutAsJsonAsync(
            $"{Employees}/{bo.Id}/account-kind",
            new { kind = "employee" },
            Ct
        );
        using var toEmployee = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}/compensation-permission",
            new { holds = true },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, demoted.StatusCode);
        var account = await org.AccountAsync(bo.Id);
        Assert.Equal(
            (AccountKind.Employee, false),
            (account.Kind, account.HasCompensationPermission)
        );
        Assert.Equal(["employee.account-kind-changed"], await org.ActionsAsync(bo.Id));
        var problem = await Problems.AssertAsync(
            toEmployee,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("holds", out _));
    }

    [Fact]
    [Trait("Req", "PPL-86")]
    public async Task A_holder_grants_and_revokes_the_compensation_permission_of_another_admin()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var granted = await admin.PutAsJsonAsync(
            $"{Employees}/{bo.Id}/compensation-permission",
            new { holds = true },
            Ct
        );
        var holds = (await org.AccountAsync(bo.Id)).HasCompensationPermission;
        using var revoked = await admin.PutAsJsonAsync(
            $"{Employees}/{bo.Id}/compensation-permission",
            new { holds = false },
            Ct
        );
        using var self = await admin.PutAsJsonAsync(
            $"{Employees}/{org.Admin.Id}/compensation-permission",
            new { holds = false },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, granted.StatusCode);
        Assert.True(holds);
        Assert.Equal(HttpStatusCode.NoContent, revoked.StatusCode);
        Assert.False((await org.AccountAsync(bo.Id)).HasCompensationPermission);
        Assert.Equal(
            [
                "employee.compensation-permission-granted",
                "employee.compensation-permission-revoked",
            ],
            await org.ActionsAsync(bo.Id)
        );
        await Problems.AssertAsync(self, HttpStatusCode.Forbidden, "people.self_change");
    }

    [Fact]
    [Trait("Req", "SEC-19")]
    public async Task A_password_reset_link_is_refused_for_a_suspended_account()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var before = await admin.GetAsync($"{Employees}/{sam.Id}/profile", Ct);
        using var suspended = await admin.PostAsync(
            $"{Employees}/{sam.Id}/suspend-access",
            null,
            Ct
        );

        using var refused = await admin.PostAsync(
            $"{Employees}/{sam.Id}/password-reset-link",
            null,
            Ct
        );
        using var after = await admin.GetAsync($"{Employees}/{sam.Id}/profile", Ct);

        Assert.Equal(HttpStatusCode.NoContent, suspended.StatusCode);
        await Problems.AssertAsync(refused, HttpStatusCode.Conflict, "common.state_changed");
        Assert.Equal(
            (true, false),
            (
                (await before.BodyAsync<GetEmployeeProfile.Response>()).Can.IssuePasswordResetLink,
                (await after.BodyAsync<GetEmployeeProfile.Response>()).Can.IssuePasswordResetLink
            )
        );
        Assert.Empty(org.Api.Mail.To(sam.Email));
    }
}
