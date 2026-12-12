using System.Net;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Dashboard;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Dashboard;

[Trait("Kind", "Integration")]
public sealed class TeamEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DASH-31")]
    [Trait("Req", "DASH-35")]
    public async Task Team_overview_labels_each_direct_report_today()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var today = org.Today;
        var lead = await org.AddStaffAsync(Ct, "Lena Lead");
        var working = await org.AddStaffAsync(Ct, "Ari Working", manager: lead);
        await org.AddPunchesAsync(working, today, "04:00-", Ct);
        var away = await org.AddStaffAsync(Ct, "Bo Away", manager: lead);
        await org.AddApprovedLeaveAsync(away, today, Ct);
        var half = await org.AddStaffAsync(Ct, "Cy Half", manager: lead);
        await org.AddApprovedLeaveAsync(half, today, Ct, DayHalf.Morning);
        var leaving = await org.AddStaffAsync(Ct, "Di Leaving", manager: lead);
        await org.EndEmploymentAsync(leaving, today.AddDays(10), Ct);
        var holidayShift = await org.AddShiftAsync("Desk", "09:00", "17:00", Ct);
        await org.AddHolidayAsync(holidayShift, today, "Founders' Day", Ct);
        await org.AddStaffAsync(Ct, "Ed Holiday", manager: lead, shiftId: holidayShift);
        await org.AddStaffAsync(Ct, "Fe Indirect", manager: working);
        var gone = await org.AddStaffAsync(Ct, "Gus Gone", manager: lead);
        await org.EndEmploymentAsync(gone, today.AddDays(-1), Ct);

        using var client = await AuthedClient.ForAsync(lead, Ct);
        var overview = await AttendanceBuilders.GetAsync<GetTeamOverview.Response>(
            client,
            "/api/v1/team/overview"
        );

        Assert.Equal(today, overview.Today);
        var byName = overview.Members.ToDictionary(m => m.Person.Name, StringComparer.Ordinal);
        Assert.Equal(
            ["Ari Working", "Bo Away", "Cy Half", "Di Leaving", "Ed Holiday"],
            overview.Members.Select(m => m.Person.Name),
            StringComparer.Ordinal
        );
        Assert.Equal(TeamDayStatus.CheckedIn, byName["Ari Working"].Today.Status);
        Assert.Equal(TeamDayStatus.OnLeave, byName["Bo Away"].Today.Status);
        Assert.Equal(
            new TeamDay(TeamDayStatus.HalfDayLeave, DayHalf.Morning, TeamDayStatus.NotCheckedIn),
            byName["Cy Half"].Today
        );
        Assert.Equal(TeamDayStatus.NotCheckedIn, byName["Di Leaving"].Today.Status);
        Assert.Equal(today.AddDays(10), byName["Di Leaving"].LeavingOn);
        Assert.Null(byName["Ari Working"].LeavingOn);
        Assert.Equal(TeamDayStatus.Holiday, byName["Ed Holiday"].Today.Status);
    }

    [Fact]
    [Trait("Req", "DASH-32")]
    [Trait("Req", "PPL-83")]
    public async Task Waiting_lists_the_direct_reports_requests_oldest_first()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var now = org.Api.Clock.GetUtcNow();
        var lead = await org.AddPersonAsync(Ct, "Lena Lead");
        var ari = await org.AddPersonAsync(Ct, "Ari Report", manager: lead);
        var bo = await org.AddPersonAsync(Ct, "Bo Report", manager: lead);
        await org.EndEmploymentAsync(bo, org.Today.AddDays(20), Ct);
        var indirect = await org.AddPersonAsync(Ct, "Cy Indirect", manager: ari);
        var expense = await org.AddExpenseAsync(ari, Ct, now.AddDays(-1));
        var leave = await org.AddWaitingLeaveAsync(bo, Ct, now.AddDays(-3));
        var correction = await org.AddWaitingCorrectionAsync(ari, Ct, now.AddDays(-2));
        await org.AddExpenseAsync(bo, Ct, now.AddDays(-4), approved: true);
        await org.AddWaitingLoanAsync(ari, Ct);
        await org.AddWaitingDocumentAsync(bo, Ct);
        await org.AddWaitingLeaveAsync(indirect, Ct, now.AddDays(-5));
        await org.AddWaitingLeaveAsync(lead, Ct, now.AddDays(-6));

        using var client = await AuthedClient.ForAsync(lead, Ct);
        var page = await AttendanceBuilders.GetAsync<PagedResponse<ListTeamWaiting.Item>>(
            client,
            "/api/v1/team/waiting"
        );

        Assert.Equal(3, page.Total);
        Assert.Equal([leave, correction, expense], page.Items.Select(i => i.Request.Id));
        Assert.Equal(
            [
                RequestKind.LeaveRequest,
                RequestKind.AttendanceCorrection,
                RequestKind.ExpenseRequest,
            ],
            page.Items.Select(i => i.Request.Kind)
        );
        Assert.Equal(org.Today.AddDays(20), page.Items[0].EmploymentEndsOn);
        Assert.Null(page.Items[1].EmploymentEndsOn);
        Assert.Equal(140.5m, page.Items[2].Request.Amount);
        Assert.Equal("Client visit", page.Items[2].Request.Title);
        Assert.Equal("Bo Report", page.Items[0].Employee.Name);

        var newest = await AttendanceBuilders.GetAsync<PagedResponse<ListTeamWaiting.Item>>(
            client,
            "/api/v1/team/waiting?sort=-submittedAt&pageSize=1&page=2"
        );
        Assert.Equal(3, newest.Total);
        Assert.Equal(correction, Assert.Single(newest.Items).Request.Id);

        var searched = await AttendanceBuilders.GetAsync<PagedResponse<ListTeamWaiting.Item>>(
            client,
            "/api/v1/team/waiting?q=bo%20rep"
        );
        Assert.Equal(leave, Assert.Single(searched.Items).Request.Id);

        using var badSort = await client.GetAsync("/api/v1/team/waiting?sort=amount", Ct);
        await Problems.AssertAsync(badSort, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Theory]
    [Trait("Req", "DASH-30")]
    [InlineData("/api/v1/team/overview")]
    [InlineData("/api/v1/team/waiting")]
    public async Task Team_endpoints_refuse_a_person_without_direct_reports(string url)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");

        using var staffClient = await AuthedClient.ForAsync(staff, Ct);
        using var refused = await staffClient.GetAsync(url, Ct);
        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");

        // An Admin with no direct reports has no My team either.
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);
        using var admin = await adminClient.GetAsync(url, Ct);
        await Problems.AssertAsync(admin, HttpStatusCode.Forbidden, "common.forbidden");
    }
}
