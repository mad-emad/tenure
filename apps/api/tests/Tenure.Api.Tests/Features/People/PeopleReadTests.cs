using System.Net;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;
using DepartmentBuilders = Tenure.Api.Tests.Features.Organization.DepartmentBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The people list, its export, the directory and profiles (02-rules/people.md PPL-24, PPL-60 to
/// PPL-63; 04-security.md AUTHZ-28, SEC-56; cross-cutting X-55).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class PeopleReadTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-61")]
    public async Task The_people_list_shows_current_people_unless_asked_for_ended_ones()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var nia = await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        var leaving = await org.AddPersonAsync(Ct, "Lou Leaving");
        var gone = await org.AddPersonAsync(Ct, "Gus Gone", joiningDate: org.Today.AddDays(-60));
        await DepartmentBuilders.EndEmploymentAsync(org, leaving, org.Today.AddDays(3), Ct);
        await DepartmentBuilders.EndEmploymentAsync(org, gone, org.Today.AddDays(-1), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var current = await admin.GetAsync(Employees, Ct);
        using var ended = await admin.GetAsync($"{Employees}?state=ended", Ct);
        using var both = await admin.GetAsync($"{Employees}?state=ended&state=invited", Ct);
        using var numbered = await admin.GetAsync($"{Employees}?state=0", Ct);
        using var exported = await admin.GetAsync($"{Employees}/export?format=csv&state=ended", Ct);
        using var searched = await admin.GetAsync($"{Employees}?q=lou", Ct);

        var items = (await current.BodyAsync<PagedResponse<ListEmployees.Item>>()).Items;
        Assert.Equal(
            ["Ada Admin", "Lou Leaving", "Nia Invited"],
            items.Select(i => i.Name).ToArray()
        );
        var invited = items.Single(i => i.Id == nia.Id);
        Assert.Equal(
            (LifecycleState.Invited, (InvitationState?)InvitationState.NotInvited),
            (invited.State, invited.InvitationState)
        );
        Assert.Equal(org.Today.AddDays(3), items.Single(i => i.Id == leaving.Id).LeavingOn);
        Assert.Equal(
            gone.Id,
            Assert.Single((await ended.BodyAsync<PagedResponse<ListEmployees.Item>>()).Items).Id
        );
        Assert.Equal(
            ["Gus Gone", "Nia Invited"],
            (await both.BodyAsync<PagedResponse<ListEmployees.Item>>())
                .Items.Select(i => i.Name)
                .ToArray()
        );
        await Problems.AssertAsync(numbered, HttpStatusCode.BadRequest, "common.malformed_request");
        var csv = await exported.Content.ReadAsStringAsync(Ct);
        Assert.Equal(HttpStatusCode.OK, exported.StatusCode);
        Assert.Contains("Gus Gone", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("Lou Leaving", csv, StringComparison.Ordinal);
        Assert.Equal(
            leaving.Id,
            Assert.Single((await searched.BodyAsync<PagedResponse<ListEmployees.Item>>()).Items).Id
        );
    }

    [Fact]
    [Trait("Req", "PPL-60")]
    public async Task The_directory_lists_invited_and_active_people_to_anyone_signed_in()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        await org.AddPersonAsync(Ct, "Nia Invited", activated: false);
        var gone = await org.AddPersonAsync(Ct, "Gus Gone", joiningDate: org.Today.AddDays(-60));
        await DepartmentBuilders.EndEmploymentAsync(org, gone, org.Today.AddDays(-1), Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);

        using var response = await client.GetAsync($"{Employees}/directory", Ct);

        var cards = (await response.BodyAsync<PagedResponse<EmployeeCard>>()).Items;
        Assert.Equal(
            ["Ada Admin", "Nia Invited", "Sam Staff"],
            cards.Select(c => c.Name).ToArray()
        );
    }

    [Fact]
    [Trait("Req", "PPL-62")]
    public async Task Anyone_signed_in_sees_the_card_and_reporting_line_but_not_an_ended_person()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead", manager: org.Admin);
        var sam = await org.AddPersonAsync(Ct, manager: lead);
        var gone = await org.AddPersonAsync(Ct, "Gus Gone", joiningDate: org.Today.AddDays(-60));
        await DepartmentBuilders.EndEmploymentAsync(org, gone, org.Today.AddDays(-1), Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await client.GetAsync($"{Employees}/{lead.Id}", Ct);
        using var hidden = await client.GetAsync($"{Employees}/{gone.Id}", Ct);
        using var shown = await admin.GetAsync($"{Employees}/{gone.Id}", Ct);

        var body = await response.BodyAsync<GetEmployee.Response>();
        Assert.Equal("Lee Lead", body.Card.Name);
        Assert.Equal(org.Admin.Id, body.ReportingManager?.Id);
        Assert.Equal(sam.Id, Assert.Single(body.DirectReports).Id);
        Assert.False(body.Can.ViewProfile);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.Equal(HttpStatusCode.OK, shown.StatusCode);
    }

    [Fact]
    [Trait("Req", "AUTHZ-28")]
    public async Task The_private_profile_is_for_self_and_admins_only()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        var other = await org.AddPersonAsync(Ct, "Oz Other");
        using var client = await AuthedClient.ForAsync(sam, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var own = await client.GetAsync($"{Employees}/{sam.Id}/profile", Ct);
        using var refused = await client.GetAsync($"{Employees}/{other.Id}/profile", Ct);
        using var asAdmin = await admin.GetAsync($"{Employees}/{sam.Id}/profile", Ct);
        using var adminSelf = await admin.GetAsync($"{Employees}/{org.Admin.Id}/profile", Ct);

        var mine = await own.BodyAsync<GetEmployeeProfile.Response>();
        Assert.Equal(sam.Email, mine.WorkEmail);
        Assert.Equal(
            (false, true, false),
            (mine.Can.Edit, mine.Can.EditOwnContact, mine.Can.SuspendAccess)
        );
        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");
        var seen = await asAdmin.BodyAsync<GetEmployeeProfile.Response>();
        Assert.Equal(
            (true, false, true, true, true, false),
            (
                seen.Can.Edit,
                seen.Can.EditOwnContact,
                seen.Can.SuspendAccess,
                seen.Can.EndEmployment,
                seen.Can.IssuePasswordResetLink,
                seen.Can.ChangeCompensationPermission
            )
        );
        var self = await adminSelf.BodyAsync<GetEmployeeProfile.Response>();
        Assert.Equal(
            (false, false, false),
            (self.Can.SuspendAccess, self.Can.EndEmployment, self.Can.ChangeAccountKind)
        );
    }

    [Fact]
    [Trait("Req", "AUTHZ-05")]
    public async Task An_unknown_profile_is_not_found_before_it_is_forbidden()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);

        using var response = await client.GetAsync($"{Employees}/{Guid.NewGuid()}/profile", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    [Trait("Req", "PPL-02")]
    public async Task The_private_profile_shows_the_shift_in_force_today()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var day = await org.AddShiftAsync(Ct);
        var late = await org.AddShiftAsync(Ct, "Late shift");
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddDays(-10));
        var nia = await org.AddPersonAsync(Ct, "Nia New", joiningDate: org.Today.AddDays(3));
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(
                    new ShiftAssignment(sam.Id, day, org.Today.AddDays(-10), ""),
                    new ShiftAssignment(sam.Id, late, org.Today.AddDays(5), ""),
                    new ShiftAssignment(nia.Id, late, org.Today.AddDays(3), "")
                );
                return Task.CompletedTask;
            },
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var working = await admin.GetAsync($"{Employees}/{sam.Id}/profile", Ct);
        using var joining = await admin.GetAsync($"{Employees}/{nia.Id}/profile", Ct);

        Assert.Equal(
            new GetEmployeeProfile.CurrentShift(day, "Day shift"),
            (await working.BodyAsync<GetEmployeeProfile.Response>()).CurrentShift
        );
        Assert.Null((await joining.BodyAsync<GetEmployeeProfile.Response>()).CurrentShift);
    }

    [Fact]
    [Trait("Req", "COMP-21")]
    public async Task The_pay_and_history_tabs_follow_the_compensation_permission_and_admin()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        using var self = await AuthedClient.ForAsync(sam, Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);
        using var nonHolder = await AuthedClient.ForAsync(bo, Ct);

        var flags = new List<(bool ViewPay, bool ViewHistory)>();
        foreach (var client in new[] { self, holder, nonHolder })
        {
            using var response = await client.GetAsync($"{Employees}/{sam.Id}/profile", Ct);
            var can = (await response.BodyAsync<GetEmployeeProfile.Response>()).Can;
            flags.Add((can.ViewPay, can.ViewHistory));
        }

        Assert.Equal([(true, false), (true, true), (false, true)], flags);
    }

    [Fact]
    [Trait("Req", "SEC-56")]
    public async Task The_export_carries_the_list_columns_and_pay_only_for_a_holder()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);
        using var nonHolder = await AuthedClient.ForAsync(bo, Ct);

        using var withPay = await holder.GetAsync($"{Employees}/export?format=Csv", Ct);
        using var withoutPay = await nonHolder.GetAsync($"{Employees}/export?format=Csv", Ct);

        Assert.Equal(HttpStatusCode.OK, withPay.StatusCode);
        var header = (await withPay.Content.ReadAsStringAsync(Ct)).TrimStart('\uFEFF').Split('\n')[
            0
        ];
        Assert.StartsWith("Full name,Employee number,Job title", header, StringComparison.Ordinal);
        Assert.Contains("Basic salary", header, StringComparison.Ordinal);
        var plain = (await withoutPay.Content.ReadAsStringAsync(Ct)).Split('\n')[0];
        Assert.DoesNotContain("Basic salary", plain, StringComparison.Ordinal);
        Assert.Equal(
            2,
            (await org.ActionsAsync(org.Id)).Count(a =>
                string.Equals(a, "organization.exported", StringComparison.Ordinal)
            )
        );
    }
}
