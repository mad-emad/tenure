using System.Net;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Leave.Requests;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

[Trait("Kind", "Integration")]
public sealed class LeaveBoundariesEndpointsTests(TestHost host)
{
    private const string Mine = "/api/v1/me/leave-requests";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Half_leave_on_a_punched_day_is_allowed_but_the_other_half_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddStaffAsync(Ct);
        using var client = await AuthedClient.ForAsync(staff, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var date = AttendanceBuilders.Monday;
        await org.AddPunchesAsync(staff, date, "09:00-12:00", Ct);

        using var full = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = date,
                endDate = date,
            }
        );
        await Problems.AssertAsync(
            full,
            HttpStatusCode.UnprocessableEntity,
            "leave.days_have_attendance"
        );
        using var morning = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = date,
                endDate = date,
                portions = new[] { new { date, half = "morning" } },
            }
        );
        Assert.Equal(HttpStatusCode.Created, morning.StatusCode);
        using var afternoon = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = date,
                endDate = date,
                portions = new[] { new { date, half = "afternoon" } },
            }
        );
        await Problems.AssertAsync(
            afternoon,
            HttpStatusCode.UnprocessableEntity,
            "leave.days_have_attendance"
        );
    }

    [Fact]
    public async Task Approval_rechecks_punches_and_rejection_requires_a_note()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var employee = await org.AddStaffAsync(Ct);
        using var owner = await AuthedClient.ForAsync(employee, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var date = AttendanceBuilders.Monday;
        var request = await LeaveRequestsEndpointsTests.SubmitAsync(owner, policy, date);
        await org.AddPunchesAsync(employee, date, "09:00-12:00", Ct);
        var path = $"/api/v1/leave-requests/{request.Id}";
        using var refused = await AttendanceBuilders.PostAsync(admin, $"{path}/approve", new { });
        await Problems.AssertAsync(refused, HttpStatusCode.Conflict, "leave.days_have_attendance");
        using var missingNote = await AttendanceBuilders.PostAsync(
            admin,
            $"{path}/reject",
            new { }
        );
        await Problems.AssertAsync(
            missingNote,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        using var rejected = await AttendanceBuilders.PostAsync(
            admin,
            $"{path}/reject",
            new { note = "Attendance already recorded" }
        );
        var result = await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            rejected,
            HttpStatusCode.OK
        );
        Assert.Equal(LeaveRequestStatus.Rejected, result.Status);
        Assert.False(result.Can.Approve);
        Assert.False(result.Can.Cancel);
    }

    [Theory]
    [InlineData("reject")]
    [InlineData("cancel")]
    [Trait("Req", "LEAVE-72")]
    public async Task Decider_gets_a_conflict_when_cancelling_terminal_leave(string action)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var employee = await org.AddStaffAsync(Ct);
        var unrelated = await org.AddStaffAsync(Ct);
        using var owner = await AuthedClient.ForAsync(employee, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var stranger = await AuthedClient.ForAsync(unrelated, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var request = await LeaveRequestsEndpointsTests.SubmitAsync(
            owner,
            policy,
            AttendanceBuilders.Monday.AddDays(7)
        );
        var path = $"/api/v1/leave-requests/{request.Id}";
        var note = new { note = "The leave dates have changed." };
        if (string.Equals(action, "cancel", StringComparison.Ordinal))
        {
            using var approved = await AttendanceBuilders.PostAsync(
                admin,
                $"{path}/approve",
                new { }
            );
            Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        }

        using var terminal = await AttendanceBuilders.PostAsync(admin, $"{path}/{action}", note);
        Assert.Equal(HttpStatusCode.OK, terminal.StatusCode);
        using var conflict = await AttendanceBuilders.PostAsync(admin, $"{path}/cancel", note);
        await Problems.AssertAsync(conflict, HttpStatusCode.Conflict, "common.state_changed");
        using var forbidden = await AttendanceBuilders.PostAsync(stranger, $"{path}/cancel", note);
        await Problems.AssertAsync(forbidden, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    public async Task Managers_see_only_direct_reports_in_requests_calendar_and_balances()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddStaffAsync(Ct, "Casey Lead");
        var report = await org.AddStaffAsync(Ct, "Robin Report", manager: manager);
        var other = await org.AddStaffAsync(Ct, "Taylor Report", manager: report);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        using var child = await AuthedClient.ForAsync(report, Ct);
        using var grandchild = await AuthedClient.ForAsync(other, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var day = org.Today.AddDays(1);
        var direct = await LeaveRequestsEndpointsTests.SubmitAsync(child, policy, day);
        await LeaveRequestsEndpointsTests.SubmitAsync(grandchild, policy, day);
        var list = await AttendanceBuilders.GetAsync<PagedResponse<RequestList.Item>>(
            lead,
            "/api/v1/team/leave-requests"
        );
        Assert.Equal(direct.Id, Assert.Single(list.Items).Id);
        var calendar = await AttendanceBuilders.GetAsync<LeaveCalendar.CalendarResponse>(
            lead,
            "/api/v1/team/leave-calendar"
        );
        Assert.Equal(report.Id, Assert.Single(calendar.Leave).Employee.Id);
        var balance = await AttendanceBuilders.GetAsync<GetLeaveBalances.Response>(
            lead,
            $"/api/v1/leave-balances/{report.Id}"
        );
        Assert.False(balance.CanAdjust);
        using var privateBalance = await lead.GetAsync($"/api/v1/leave-balances/{other.Id}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, privateBalance.StatusCode);
        using var refusedTeam = await grandchild.GetAsync("/api/v1/team/leave-calendar", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, refusedTeam.StatusCode);
    }
}
