using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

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
}
