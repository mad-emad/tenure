using System.Net;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.LeavePolicies;
using Tenure.Api.Tests.Features.Attendance;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Leave;

[Trait("Kind", "Integration")]
public sealed class LeavePoliciesEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Paid_policy_adjustment_is_admin_only_and_replaces_the_previous_statement()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddStaffAsync(Ct);
        using var self = await AuthedClient.ForAsync(person, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var policy = await LeaveRequestsEndpointsTests.AddPolicyAsync(org, unpaid: false);
        var path = $"/api/v1/leave-balances/{person.Id}/{policy}";
        using var forbidden = await AttendanceBuilders.PutAsync(
            self,
            path,
            new { balanceDays = 10m, reason = "Opening balance" }
        );
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var own = await AttendanceBuilders.PutAsync(
            admin,
            $"/api/v1/leave-balances/{org.Admin.Id}/{policy}",
            new { balanceDays = 10m, reason = "Opening balance" }
        );
        await Problems.AssertAsync(own, HttpStatusCode.Forbidden, "people.self_change");
        using var adjusted = await AttendanceBuilders.PutAsync(
            admin,
            path,
            new { balanceDays = 10m, reason = "Opening balance" }
        );
        var balance = await AttendanceBuilders.ReadAsync<LeavePolicyBalance>(
            adjusted,
            HttpStatusCode.OK
        );
        Assert.Equal(10m, balance.Figures!.Balance);
        using var replaced = await AttendanceBuilders.PutAsync(
            admin,
            path,
            new { balanceDays = 8m, reason = "Corrected opening balance" }
        );
        var result = await AttendanceBuilders.ReadAsync<LeavePolicyBalance>(
            replaced,
            HttpStatusCode.OK
        );
        Assert.Equal(8m, result.Figures!.Balance);
        Assert.Equal(
            "Corrected opening balance",
            Assert
                .Single(result.History, entry =>
                    entry.Kind == Tenure.Api.Features.Leave.LeaveLedgerKind.Adjustment
                )
                .Note
        );
    }

    [Fact]
    public async Task Admin_creates_a_scoped_policy_and_cannot_delete_it_after_a_request()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddStaffAsync(Ct);
        var excluded = await org.AddStaffAsync(Ct, "Robin Peer");
        using var owner = await AuthedClient.ForAsync(person, Ct);
        using var other = await AuthedClient.ForAsync(excluded, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        const string path = "/api/v1/leave-policies";
        var newPolicy = new
        {
            name = "Personal leave",
            color = "blue",
            type = "unpaid",
            validFrom = AttendanceBuilders.Joined,
            audienceScope = "employees",
            audienceIds = new[] { person.Id },
        };
        using var denied = await AttendanceBuilders.PostAsync(owner, path, newPolicy);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var created = await AttendanceBuilders.PostAsync(admin, path, newPolicy);
        var policy = await AttendanceBuilders.ReadAsync<PolicyResponse>(
            created,
            HttpStatusCode.Created
        );
        var visible = await AttendanceBuilders.GetAsync<GetMyLeaveBalances.Response>(
            owner,
            "/api/v1/me/leave-balances"
        );
        Assert.Equal(policy.Id, Assert.Single(visible.Policies).Policy.Id);
        var hidden = await AttendanceBuilders.GetAsync<GetMyLeaveBalances.Response>(
            other,
            "/api/v1/me/leave-balances"
        );
        Assert.Empty(hidden.Policies);
        await LeaveRequestsEndpointsTests.SubmitAsync(owner, policy.Id, org.Today);
        using var deleted = await admin.DeleteAsync($"{path}/{policy.Id}", Ct);
        await Problems.AssertAsync(deleted, HttpStatusCode.Conflict, "common.in_use");
        using var changeType = await AttendanceBuilders.PutAsync(
            admin,
            $"{path}/{policy.Id}",
            new
            {
                name = "Personal leave",
                color = "blue",
                type = "paid",
                entitlementDays = 10m,
                accrualFrequency = "yearly",
                validFrom = AttendanceBuilders.Joined,
                audienceScope = "employees",
                audienceIds = new[] { person.Id },
            }
        );
        await Problems.AssertAsync(changeType, HttpStatusCode.Conflict, "leave.policy_in_use");
    }

    [Fact]
    public async Task Unpaid_refuses_paid_terms_and_invalid_audience_references_are_rejected()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        const string path = "/api/v1/leave-policies";

        using var badUnpaid = await AttendanceBuilders.PostAsync(
            admin,
            path,
            new
            {
                name = "Bad unpaid",
                color = "blue",
                type = "unpaid",
                entitlementDays = 10m,
                validFrom = AttendanceBuilders.Joined,
                audienceScope = "everyone",
            }
        );
        await Problems.AssertAsync(
            badUnpaid,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );

        using var badRef = await AttendanceBuilders.PostAsync(
            admin,
            path,
            new
            {
                name = "Missing company",
                color = "blue",
                type = "unpaid",
                validFrom = AttendanceBuilders.Joined,
                audienceScope = "company",
                audienceIds = new[] { Guid.NewGuid() },
            }
        );
        await Problems.AssertAsync(
            badRef,
            HttpStatusCode.UnprocessableEntity,
            "common.invalid_reference"
        );
    }

    [Fact]
    public async Task Editing_entitlement_immediately_recomputes_balances()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var person = await org.AddStaffAsync(Ct);
        using var owner = await AuthedClient.ForAsync(person, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        const string path = "/api/v1/leave-policies";

        using var created = await AttendanceBuilders.PostAsync(
            admin,
            path,
            PaidCompanyPolicy(org.CompanyId, 20m)
        );
        var policy = await AttendanceBuilders.ReadAsync<PolicyResponse>(
            created,
            HttpStatusCode.Created
        );
        var before = await AttendanceBuilders.GetAsync<GetMyLeaveBalances.Response>(
            owner,
            "/api/v1/me/leave-balances"
        );
        Assert.Equal(20m, Assert.Single(before.Policies).Figures!.Balance);

        using var updated = await AttendanceBuilders.PutAsync(
            admin,
            $"{path}/{policy.Id}",
            PaidCompanyPolicy(org.CompanyId, 26m)
        );
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = await AttendanceBuilders.GetAsync<GetMyLeaveBalances.Response>(
            owner,
            "/api/v1/me/leave-balances"
        );
        Assert.Equal(26m, Assert.Single(after.Policies).Figures!.Balance);
    }

    private static object PaidCompanyPolicy(Guid companyId, decimal entitlementDays) =>
        new
        {
            name = "Annual leave",
            color = "emerald",
            type = "paid",
            entitlementDays,
            accrualFrequency = "yearly",
            grantTiming = "startOfPeriod",
            resetFrequency = "yearly",
            carryForwardDays = 5m,
            validFrom = AttendanceBuilders.Joined,
            audienceScope = "company",
            audienceIds = new[] { companyId },
        };
}
