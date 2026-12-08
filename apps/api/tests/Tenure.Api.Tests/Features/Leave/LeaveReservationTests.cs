using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Leave.Requests;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

[Trait("Kind", "Integration")]
public sealed class LeaveReservationTests(TestHost host)
{
    private const string Mine = "/api/v1/me/leave-requests";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Concurrent_requests_for_distinct_days_cannot_both_spend_the_same_balance()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddStaffAsync(Ct);
        using var client = await AuthedClient.ForAsync(person, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: false);
        Task<HttpResponseMessage> Request(DateOnly date) =>
            AttendanceBuilders.PostAsync(
                client,
                Mine,
                new
                {
                    leavePolicyId = policy,
                    startDate = date,
                    endDate = date,
                }
            );
        var results = await Task.WhenAll(Request(org.Today), Request(org.Today.AddDays(1)));
        using var first = results[0];
        using var second = results[1];
        Assert.Single(results, result => result.StatusCode == HttpStatusCode.Created);
        await Problems.AssertAsync(
            Assert.Single(results, result => result.StatusCode != HttpStatusCode.Created),
            HttpStatusCode.UnprocessableEntity,
            "leave.insufficient_balance"
        );
    }

    [Fact]
    public async Task New_holiday_immediately_refunds_previously_approved_paid_leave()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddStaffAsync(Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: false);
        using var owner = await AuthedClient.ForAsync(person, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var request = await LeaveRequestsEndpointsTests.SubmitAsync(owner, policy, org.Today);
        var path = $"/api/v1/leave-requests/{request.Id}";
        using var approval = await AttendanceBuilders.PostAsync(admin, $"{path}/approve", new { });
        var approved = await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            approval,
            HttpStatusCode.OK
        );
        Assert.Equal(1m, approved.Total);
        await org.AddHolidayAsync(await org.StandardShiftIdAsync(), org.Today, "Team day off", Ct);
        var current = await AttendanceBuilders.GetAsync<LeaveRequestResponse>(owner, path);
        var balance = await AttendanceBuilders.GetAsync<GetMyLeaveBalances.Response>(
            owner,
            "/api/v1/me/leave-balances"
        );
        Assert.Equal(0m, current.Total);
        Assert.Equal(1m, Assert.Single(balance.Policies).Figures!.Balance);
    }

    [Fact]
    public async Task A_sole_admins_leave_is_approved_automatically()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var request = await LeaveRequestsEndpointsTests.SubmitAsync(admin, policy, org.Today);
        Assert.Equal(LeaveRequestStatus.Approved, request.Status);
        Assert.Null(request.DecidedBy);
        Assert.NotNull(request.DecidedAt);
        Assert.False(request.Can.Cancel);
        // NTF-08: an automatic step produces no notification.
        Assert.Equal(
            0,
            await org.ReadAsync(db =>
                db.Set<Notification>().CountAsync(n => n.EntityId == request.Id, Ct)
            )
        );
    }

    [Fact]
    public async Task Split_halves_fit_and_approver_sees_other_reports_away()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddStaffAsync(Ct, "Casey Lead");
        var report = await org.AddStaffAsync(Ct, "Robin Report", manager: manager);
        var peer = await org.AddStaffAsync(Ct, "Jordan Peer", manager: manager);
        using var owner = await AuthedClient.ForAsync(report, Ct);
        using var other = await AuthedClient.ForAsync(peer, Ct);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var tomorrow = org.Today.AddDays(1);

        var first = await SubmitHalfAsync(owner, policy, tomorrow, "morning");
        using var afternoon = await AttendanceBuilders.PostAsync(
            owner,
            Mine,
            HalfBody(policy, tomorrow, "afternoon")
        );
        Assert.Equal(HttpStatusCode.Created, afternoon.StatusCode);

        var peerRequest = await LeaveRequestsEndpointsTests.SubmitAsync(other, policy, tomorrow);
        using var approvePeer = await AttendanceBuilders.PostAsync(
            lead,
            $"/api/v1/leave-requests/{peerRequest.Id}/approve",
            new { }
        );
        Assert.Equal(HttpStatusCode.OK, approvePeer.StatusCode);
        var detail = await AttendanceBuilders.GetAsync<LeaveRequestResponse>(
            lead,
            $"/api/v1/leave-requests/{first.Id}"
        );
        Assert.Equal(peer.Id, Assert.Single(detail.OtherReportsAway).Employee.Id);
    }

    [Fact]
    public async Task Approved_cancellation_refuses_owner_and_started_leave()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddStaffAsync(Ct, "Casey Lead");
        var report = await org.AddStaffAsync(Ct, "Robin Report", manager: manager);
        using var owner = await AuthedClient.ForAsync(report, Ct);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var started = await LeaveRequestsEndpointsTests.SubmitAsync(owner, policy, org.Today);
        using var approveStarted = await AttendanceBuilders.PostAsync(
            lead,
            $"/api/v1/leave-requests/{started.Id}/approve",
            new { }
        );
        Assert.Equal(HttpStatusCode.OK, approveStarted.StatusCode);
        using var ownerCancel = await AttendanceBuilders.PostAsync(
            owner,
            $"/api/v1/leave-requests/{started.Id}/cancel",
            new { note = "Change of mind" }
        );
        await Problems.AssertAsync(ownerCancel, HttpStatusCode.Forbidden, "leave.own_request");
        using var tooLate = await AttendanceBuilders.PostAsync(
            lead,
            $"/api/v1/leave-requests/{started.Id}/cancel",
            new { note = "Too late" }
        );
        await Problems.AssertAsync(tooLate, HttpStatusCode.Conflict, "common.state_changed");
    }

    private static object HalfBody(Guid policy, DateOnly date, string half) =>
        new
        {
            leavePolicyId = policy,
            startDate = date,
            endDate = date,
            portions = new[] { new { date, half } },
        };

    private static async Task<LeaveRequestResponse> SubmitHalfAsync(
        HttpClient client,
        Guid policy,
        DateOnly date,
        string half
    )
    {
        using var response = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            HalfBody(policy, date, half)
        );
        return await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            response,
            HttpStatusCode.Created
        );
    }

    [Fact]
    public async Task Submission_enforces_range_scope_working_days_and_portion_rules()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddStaffAsync(Ct);
        using var client = await AuthedClient.ForAsync(person, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: true);
        var saturday = org.Today.AddDays(3);
        var sunday = saturday.AddDays(1);

        using var weekend = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = saturday,
                endDate = sunday,
            }
        );
        await Problems.AssertAsync(
            weekend,
            HttpStatusCode.UnprocessableEntity,
            "leave.no_working_days"
        );

        using var badPortion = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = org.Today,
                endDate = sunday,
                portions = new[] { new { date = saturday, half = "morning" } },
            }
        );
        await Problems.AssertAsync(
            badPortion,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );

        var pastYear = new DateOnly(org.Today.Year - 1, 12, 31);
        using var oldYear = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = pastYear,
                endDate = pastYear,
            }
        );
        await Problems.AssertAsync(
            oldYear,
            HttpStatusCode.UnprocessableEntity,
            "leave.outside_leave_years"
        );
    }
}
