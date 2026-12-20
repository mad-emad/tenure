using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Leave.Requests;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

[Trait("Kind", "Integration")]
public sealed class LeaveRequestsEndpointsTests(TestHost host)
{
    private const string Mine = "/api/v1/me/leave-requests";
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Preview_and_submission_count_the_same_half_days_and_reject_overlap()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var employee = await org.AddStaffAsync(Ct);
        using var client = await AuthedClient.ForAsync(employee, Ct);
        var policy = await AddPolicyAsync(org, unpaid: true);
        var friday = org.Today.AddDays(2);
        var monday = friday.AddDays(3);
        var values = new
        {
            leavePolicyId = policy,
            startDate = friday,
            endDate = monday,
            portions = new[] { new { date = monday, half = "afternoon" } },
        };

        using var shown = await AttendanceBuilders.PostAsync(client, $"{Mine}/preview", values);
        var preview = await AttendanceBuilders.ReadAsync<PreviewLeaveRequest.Response>(
            shown,
            HttpStatusCode.OK
        );
        Assert.Equal(1.5m, preview.Total);
        Assert.Equal(2, preview.NotCounted.Count);
        Assert.Null(preview.LowestProjectedBalance);
        using var response = await AttendanceBuilders.PostAsync(client, Mine, values);
        var request = await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            response,
            HttpStatusCode.Created
        );
        Assert.Equal(preview.Total, request.Total);
        Assert.True(request.Can.Cancel);
        using var overlap = await AttendanceBuilders.PostAsync(client, Mine, values);
        await Problems.AssertAsync(overlap, HttpStatusCode.Conflict, "leave.leave_overlap");
        using var cancel = await AttendanceBuilders.PostAsync(
            client,
            $"/api/v1/leave-requests/{request.Id}/cancel",
            new { }
        );
        var cancelled = await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            cancel,
            HttpStatusCode.OK
        );
        Assert.Equal(LeaveRequestStatus.Cancelled, cancelled.Status);
        using var released = await AttendanceBuilders.PostAsync(client, Mine, values);
        Assert.Equal(HttpStatusCode.Created, released.StatusCode);
    }

    [Fact]
    public async Task Submit_and_approve_preserve_owner_and_manager_boundaries()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddStaffAsync(Ct, "Casey Lead");
        var employee = await org.AddStaffAsync(Ct, manager: manager);
        var other = await org.AddStaffAsync(Ct, "Robin Peer");
        using var owner = await AuthedClient.ForAsync(employee, Ct);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        using var outsider = await AuthedClient.ForAsync(other, Ct);
        var policy = await AddPolicyAsync(org, unpaid: true);
        var request = await SubmitAsync(owner, policy, org.Today.AddDays(1));
        var path = $"/api/v1/leave-requests/{request.Id}";

        using var deniedRead = await outsider.GetAsync(path, Ct);
        await Problems.AssertAsync(deniedRead, HttpStatusCode.Forbidden, "common.forbidden");
        using var own = await AttendanceBuilders.PostAsync(owner, $"{path}/approve", new { });
        await Problems.AssertAsync(own, HttpStatusCode.Forbidden, "leave.own_request");
        using var approved = await AttendanceBuilders.PostAsync(
            lead,
            $"{path}/approve",
            new { note = "Confirmed" }
        );
        var decided = await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            approved,
            HttpStatusCode.OK
        );
        Assert.Equal(manager.Id, decided.DecidedBy?.Id);
        Assert.Equal(LeaveRequestStatus.Approved, decided.Status);
        Assert.True(decided.Can.CancellationNeedsNote);
        using var noNote = await AttendanceBuilders.PostAsync(lead, $"{path}/cancel", new { });
        await Problems.AssertAsync(noNote, HttpStatusCode.BadRequest, "common.validation_failed");
        using var cancel = await AttendanceBuilders.PostAsync(
            lead,
            $"{path}/cancel",
            new { note = "Rescheduled" }
        );
        var cancelled = await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            cancel,
            HttpStatusCode.OK
        );
        Assert.Equal(LeaveRequestStatus.Cancelled, cancelled.Status);
        Assert.Equal(manager.Id, cancelled.CancelledBy?.Id);
    }

    [Fact]
    public async Task Paid_waiting_requests_reserve_balance_and_approval_checks_it_again()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var employee = await org.AddStaffAsync(Ct);
        var policy = await AddPolicyAsync(org, unpaid: false);
        using var owner = await AuthedClient.ForAsync(employee, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var request = await SubmitAsync(owner, policy, org.Today);
        using var refused = await AttendanceBuilders.PostAsync(
            owner,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = org.Today.AddDays(1),
                endDate = org.Today.AddDays(1),
            }
        );
        var problem = await Problems.AssertAsync(
            refused,
            HttpStatusCode.UnprocessableEntity,
            "leave.insufficient_balance"
        );
        Assert.StartsWith(
            "Short by 1 day on ",
            problem.GetProperty("detail").GetString(),
            StringComparison.Ordinal
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(
                    new LeaveBalanceAdjustment(
                        employee.Id,
                        policy,
                        0m,
                        org.Today,
                        "Updated opening balance"
                    )
                );
                return Task.CompletedTask;
            },
            Ct
        );
        using var approval = await AttendanceBuilders.PostAsync(
            admin,
            $"/api/v1/leave-requests/{request.Id}/approve",
            new { }
        );
        await Problems.AssertAsync(approval, HttpStatusCode.Conflict, "leave.insufficient_balance");
        Assert.Equal(
            LeaveRequestStatus.Waiting,
            await org.ReadAsync(db =>
                db.Set<LeaveRequest>()
                    .Where(row => row.Id == request.Id)
                    .Select(row => row.Status)
                    .SingleAsync(Ct)
            )
        );
    }

    internal static async Task<Guid> AddPolicyAsync(TestOrganization org, bool unpaid)
    {
        var start = AttendanceBuilders.Joined;
        var policy = unpaid
            ? LeavePolicy.Unpaid("Personal leave", start)
            : LeavePolicy.Paid(
                "Annual leave",
                start,
                1m,
                AccrualFrequency.Yearly,
                GrantTiming.StartOfPeriod,
                ResetFrequency.Yearly
            );
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(policy);
                return Task.CompletedTask;
            },
            Ct
        );
        return policy.Id;
    }

    internal static async Task<LeaveRequestResponse> SubmitAsync(
        HttpClient client,
        Guid policy,
        DateOnly date
    )
    {
        using var response = await AttendanceBuilders.PostAsync(
            client,
            Mine,
            new
            {
                leavePolicyId = policy,
                startDate = date,
                endDate = date,
            }
        );
        return await AttendanceBuilders.ReadAsync<LeaveRequestResponse>(
            response,
            HttpStatusCode.Created
        );
    }
}
