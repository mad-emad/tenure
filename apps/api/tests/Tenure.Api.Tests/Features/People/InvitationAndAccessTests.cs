using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// Invitations, password-reset links, cancelling an invitation, access, account kind and the
/// compensation permission (02-rules/people.md PPL-20 to PPL-25, PPL-41, PPL-43, PPL-45, PPL-46,
/// PPL-48, PPL-86; 04-security.md SEC-19).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class InvitationAndAccessTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-41")]
    public async Task An_invitation_is_issued_only_to_an_invited_person()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var nia = await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var sent = await admin.PostAsync($"{Employees}/{nia.Id}/invitation", null, Ct);
        using var refused = await admin.PostAsync($"{Employees}/{sam.Id}/invitation", null, Ct);

        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.Equal(LinkDelivery.Emailed(), await sent.BodyAsync<LinkDelivery>());
        Assert.Single(org.Api.Mail.To(nia.Email));
        Assert.Equal(["employee.invitation-issued"], await org.ActionsAsync(nia.Id));
        await Problems.AssertAsync(refused, HttpStatusCode.Conflict, "common.state_changed");
    }

    [Fact]
    [Trait("Req", "PPL-22")]
    public async Task Without_email_delivery_the_admin_is_shown_the_link_once()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var nia = await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        // A demo organization sends no email (DEMO-40), so the link is shown instead.
        await org.MakeDemoAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Ct);

        // The host's clock is shared, and other tests may move it while this request runs.
        var before = org.Api.Clock.GetUtcNow();
        using var sent = await admin.PostAsync($"{Employees}/{nia.Id}/invitation", null, Ct);
        var after = org.Api.Clock.GetUtcNow();

        var delivery = await sent.BodyAsync<LinkDelivery>();
        Assert.Equal(LinkDeliveryKind.Link, delivery.Delivery);
        Assert.StartsWith("http://localhost/", delivery.Link, StringComparison.Ordinal);
        Assert.InRange(delivery.ExpiresAt!.Value, before.AddDays(7), after.AddDays(7));
        Assert.Empty(org.Api.Mail.To(nia.Email));
    }

    [Fact]
    [Trait("Req", "PPL-20")]
    public async Task Invite_selected_refuses_the_whole_batch_when_one_person_is_not_invited()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var nia = await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        var ike = await org.AddPersonAsync(Ct, "Ike Invited", activated: false);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var refused = await admin.PostAsJsonAsync(
            $"{Employees}/invitations",
            new { employeeIds = new[] { nia.Id, sam.Id } },
            Ct
        );
        using var sent = await admin.PostAsJsonAsync(
            $"{Employees}/invitations",
            new { employeeIds = new[] { nia.Id, ike.Id } },
            Ct
        );

        await Problems.AssertAsync(refused, HttpStatusCode.Conflict, "common.state_changed");
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        var body = await sent.BodyAsync<SendInvitations.Response>();
        Assert.Equal(
            new[] { nia.Id, ike.Id }.Order(),
            body.Items.Select(i => i.EmployeeId).Order()
        );
        Assert.Single(org.Api.Mail.To(nia.Email));
        Assert.Single(org.Api.Mail.To(ike.Email));
    }

    [Fact]
    [Trait("Req", "PPL-25")]
    public async Task A_password_reset_link_is_issued_only_for_an_active_person()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var nia = await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var issued = await admin.PostAsync(
            $"{Employees}/{sam.Id}/password-reset-link",
            null,
            Ct
        );
        using var refused = await admin.PostAsync(
            $"{Employees}/{nia.Id}/password-reset-link",
            null,
            Ct
        );

        Assert.Equal(HttpStatusCode.OK, issued.StatusCode);
        Assert.Single(org.Api.Mail.To(sam.Email));
        Assert.Equal(["employee.password-reset-link-issued"], await org.ActionsAsync(sam.Id));
        await Problems.AssertAsync(refused, HttpStatusCode.Conflict, "common.state_changed");
    }

    [Fact]
    [Trait("Req", "PPL-43")]
    public async Task Cancelling_an_invitation_removes_a_person_without_history()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var created = await admin.PostAsJsonAsync(Employees, org.NewPerson(shiftId), Ct);
        var id = (await created.BodyAsync<CreateEmployee.Response>()).Id;
        using var comment = await admin.PostAsJsonAsync(
            "/api/v1/record-comments",
            new { employeeId = id, body = "Starts next week." },
            Ct
        );

        using var response = await admin.PostAsync($"{Employees}/{id}/cancel-invitation", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(
            (0, 0, 0, 0),
            await org.ReadAsync(async db =>
                (
                    await db.Set<Employee>().CountAsync(e => e.Id == id, Ct),
                    await db.Set<Account>().CountAsync(a => a.Id == id, Ct),
                    await db.Set<ShiftAssignment>().CountAsync(a => a.EmployeeId == id, Ct),
                    await db.Set<Comment>().CountAsync(c => c.EmployeeId == id, Ct)
                )
            )
        );
        Assert.Contains(
            "employee.invitation-cancelled",
            await org.ActionsAsync(id),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "PPL-48")]
    public async Task An_invitation_cannot_be_cancelled_once_the_person_has_history()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var nia = await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        var sam = await org.AddPersonAsync(Ct);
        await org.AddAttendanceDayAsync(nia, org.Today, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var history = await admin.PostAsync(
            $"{Employees}/{nia.Id}/cancel-invitation",
            null,
            Ct
        );
        using var active = await admin.PostAsync(
            $"{Employees}/{sam.Id}/cancel-invitation",
            null,
            Ct
        );

        await Problems.AssertAsync(history, HttpStatusCode.Conflict, "people.has_history");
        await Problems.AssertAsync(active, HttpStatusCode.Conflict, "common.state_changed");
    }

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
