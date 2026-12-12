using System.Net;
using Tenure.Api.Features.Dashboard;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

[Trait("Kind", "Integration")]
public sealed class DashboardEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DASH-10")]
    public async Task Head_count_splits_everyone_not_ended_by_registration()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddPersonAsync(Ct, "Rae Registered");
        var invited = await org.AddPersonAsync(Ct, "Ivy Invited", activated: false);
        await org.AddInvitationAsync(invited, Ct);
        var expired = await org.AddPersonAsync(Ct, "Eve Expired", activated: false);
        await org.AddInvitationAsync(expired, Ct, expired: true);
        await org.AddPersonAsync(Ct, "Nia Never", activated: false);
        var gone = await org.AddPersonAsync(Ct, "Gus Gone", joiningDate: org.Today.AddYears(-1));
        await org.EndEmploymentAsync(gone, org.Today.AddDays(-1), Ct);

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var dashboard = await AttendanceBuilders.GetAsync<GetDashboard.Response>(
            admin,
            "/api/v1/dashboard"
        );

        var count = dashboard.HeadCount;
        Assert.Equal(5, count.Total);
        Assert.Equal(2, count.Registered);
        Assert.Equal(1, count.YetToRegister);
        Assert.Equal(2, count.NotInvited);
        Assert.Equal(count.Total, count.Registered + count.YetToRegister + count.NotInvited);
        var company = Assert.Single(count.ByCompany);
        Assert.Equal(5, company.Count);
        var noDepartment = Assert.Single(count.ByDepartment);
        Assert.Null(noDepartment.Id);
    }

    [Fact]
    [Trait("Req", "DASH-11")]
    public async Task Waiting_decisions_count_every_module_across_the_organization()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var kim = await org.AddPersonAsync(Ct, "Kim Staff");
        await org.AddWaitingLeaveAsync(sam, Ct);
        await org.AddWaitingLeaveAsync(kim, Ct);
        await org.AddWaitingCorrectionAsync(sam, Ct);
        await org.AddExpenseAsync(sam, Ct);
        await org.AddExpenseAsync(kim, Ct, approved: true);
        await org.AddWaitingLoanAsync(kim, Ct);
        await org.AddWaitingDocumentAsync(sam, Ct);
        await org.AddExitAsync(kim, ExitKind.Resignation, Ct);
        await org.AddExitAsync(sam, ExitKind.Termination, Ct);

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var waiting = (
            await AttendanceBuilders.GetAsync<GetDashboard.Response>(admin, "/api/v1/dashboard")
        ).Waiting;

        Assert.Equal(new GetDashboard.WaitingDecisions(2, 1, 1, 1, 1, 1, 2), waiting);
    }

    [Fact]
    [Trait("Req", "DASH-12")]
    [Trait("Req", "DASH-13")]
    public async Task New_hires_and_leavers_fall_within_14_days_of_today()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var today = org.Today;
        var joined = await org.AddPersonAsync(Ct, "Jo Joined", joiningDate: today.AddDays(-3));
        var starting = await org.AddPersonAsync(Ct, "Stu Starting", joiningDate: today.AddDays(14));
        var later = await org.AddPersonAsync(Ct, "Lou Later", joiningDate: today.AddDays(15));
        var left = await org.AddPersonAsync(Ct, "Lee Left", joiningDate: today.AddYears(-2));
        await org.EndEmploymentAsync(left, today.AddDays(-5), Ct);
        var leaving = await org.AddPersonAsync(Ct, "Liv Leaving", joiningDate: today.AddYears(-2));
        await org.EndEmploymentAsync(leaving, today.AddDays(10), Ct);
        var longGone = await org.AddPersonAsync(Ct, "Old Gone", joiningDate: today.AddYears(-3));
        await org.EndEmploymentAsync(longGone, today.AddDays(-20), Ct);

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var dashboard = await AttendanceBuilders.GetAsync<GetDashboard.Response>(
            admin,
            "/api/v1/dashboard"
        );

        var hires = dashboard.NewHires.Select(h => h.Person.Id).ToList();
        Assert.Contains(joined.Id, hires);
        Assert.Contains(starting.Id, hires);
        Assert.DoesNotContain(later.Id, hires);
        Assert.Equal(
            dashboard.NewHires.OrderBy(h => h.Date).Select(h => h.Date),
            dashboard.NewHires.Select(h => h.Date)
        );

        Assert.Equal([left.Id, leaving.Id], dashboard.Leaving.Select(l => l.Person.Id));
        Assert.Equal(EmploymentEndReason.Resigned, dashboard.Leaving[0].EndReason);
        Assert.Equal(today.AddDays(10), dashboard.Leaving[1].Date);
    }

    [Fact]
    [Trait("Req", "DASH-14")]
    [Trait("Req", "DASH-15")]
    public async Task Birthdays_and_anniversaries_list_the_matching_date_within_7_days()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var today = org.Today;
        var soon = await org.AddPersonAsync(Ct, "Bea Birthday");
        await org.SetBirthDateAsync(
            soon,
            new DateOnly(1990, today.Month, today.Day).AddDays(2),
            Ct
        );
        var far = await org.AddPersonAsync(Ct, "Fay Far");
        await org.SetBirthDateAsync(
            far,
            new DateOnly(1990, today.Month, today.Day).AddDays(20),
            Ct
        );
        var veteran = await org.AddPersonAsync(
            Ct,
            "Vic Veteran",
            joiningDate: today.AddYears(-3).AddDays(-4)
        );
        var gone = await org.AddPersonAsync(Ct, "Gil Gone", joiningDate: today.AddYears(-3));
        await org.SetBirthDateAsync(gone, new DateOnly(1990, today.Month, today.Day), Ct);
        await org.EndEmploymentAsync(gone, today.AddDays(-1), Ct);

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var dashboard = await AttendanceBuilders.GetAsync<GetDashboard.Response>(
            admin,
            "/api/v1/dashboard"
        );

        var birthday = Assert.Single(dashboard.Birthdays);
        Assert.Equal(soon.Id, birthday.Person.Id);
        Assert.Equal(today.AddDays(2), birthday.Date);
        var anniversary = Assert.Single(dashboard.Anniversaries);
        Assert.Equal(veteran.Id, anniversary.Person.Id);
        Assert.Equal(today.AddDays(-4), anniversary.Date);
        Assert.Equal(3, anniversary.Years);
    }

    [Fact]
    [Trait("Req", "DASH-01")]
    public async Task Only_admins_read_the_dashboard()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");
        await org.AddPersonAsync(Ct, "Rio Report", manager: staff);

        using var client = await AuthedClient.ForAsync(staff, Ct);
        using var response = await client.GetAsync("/api/v1/dashboard", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }
}
