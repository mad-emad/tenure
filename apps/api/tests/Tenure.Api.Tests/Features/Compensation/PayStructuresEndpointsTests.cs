using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.PayStructures;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>
/// Pay structure endpoints: visibility, edits, component assignments, list and audit secrecy
/// (COMP-10 to COMP-15, COMP-20 to COMP-26, X-48, ACT-05).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class PayStructuresEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "COMP-12")]
    public async Task Holder_edits_pay_structure_and_assignments_without_storing_amounts_in_audit()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var housing = await org.AddSalaryComponentAsync(
            "Housing",
            SalaryComponentKind.Earning,
            ct: Ct
        );
        var pension = await org.AddSalaryComponentAsync(
            "Pension",
            SalaryComponentKind.Deduction,
            ct: Ct
        );
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}",
            new { basicSalary = 4_000m, paymentMethod = "cash" },
            Ct
        );
        await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}/components",
            new
            {
                salaryComponentId = housing,
                calculation = "flat",
                amount = 800m,
            },
            Ct
        );
        using var addPct = await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}/components",
            new
            {
                salaryComponentId = pension,
                calculation = "percentage",
                percentage = 5m,
            },
            Ct
        );
        var structure = await addPct.Content.ReadFromJsonAsync<PayStructureResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.True(structure!.Can.Edit);
        Assert.Equal(
            200m,
            structure.Components.Single(c => c.SalaryComponentId == pension).LineAmount
        );

        var id = structure.Components.Single(c => c.SalaryComponentId == housing).Id;
        await UpdateAndRemoveComponentAsync(holder, sam.Id, id);
        await AssertAuditHasNoAmountsAsync(org, sam.Id, expectedCount: 5);
    }

    private static async Task UpdateAndRemoveComponentAsync(
        HttpClient holder,
        Guid employeeId,
        Guid assignmentId
    )
    {
        await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{employeeId}/components/{assignmentId}",
            new { calculation = "flat", amount = 900m },
            Ct
        );
        using var removed = await holder.DeleteAsync(
            $"/api/v1/pay-structures/{employeeId}/components/{assignmentId}",
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
    }

    [Fact]
    [Trait("Req", "COMP-11")]
    public async Task Duplicate_inactive_ended_and_self_rules_are_enforced()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var ended = await org.AddPersonAsync(Ct, "Eli Ended", joiningDate: org.Today.AddDays(-10));
        await org.EndEmploymentAsync(ended, org.Today.AddDays(-1), Ct);
        var active = await org.AddSalaryComponentAsync("Housing", ct: Ct);
        var inactive = await org.AddSalaryComponentAsync("Old perk", isActive: false, ct: Ct);
        await org.AssignFlatComponentAsync(sam, active, 500m, Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        using var own = await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{org.Admin.Id}",
            new { basicSalary = 9_000m, paymentMethod = "bankTransfer" },
            Ct
        );
        await Problems.AssertAsync(own, HttpStatusCode.Forbidden, "people.self_change");

        using var endedEdit = await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{ended.Id}",
            new { basicSalary = 1_000m, paymentMethod = "bankTransfer" },
            Ct
        );
        await Problems.AssertAsync(endedEdit, HttpStatusCode.Conflict, "common.state_changed");

        using var off = await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}/components",
            new
            {
                salaryComponentId = inactive,
                calculation = "flat",
                amount = 50m,
            },
            Ct
        );
        var offProblem = await Problems.AssertAsync(
            off,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.Contains(
            "switched off",
            offProblem.GetProperty("errors").GetProperty("salaryComponentId")[0].GetString(),
            StringComparison.Ordinal
        );

        using var duplicate = await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}/components",
            new
            {
                salaryComponentId = active,
                calculation = "flat",
                amount = 100m,
            },
            Ct
        );
        await Problems.AssertAsync(duplicate, HttpStatusCode.Conflict, "common.conflict");
    }

    [Fact]
    [Trait("Req", "X-12")]
    public async Task More_than_two_decimals_and_out_of_range_percentage_are_validation_errors()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var active = await org.AddSalaryComponentAsync("Housing", ct: Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        using var decimals = await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}",
            new { basicSalary = 1_000.123m, paymentMethod = "bankTransfer" },
            Ct
        );
        await Problems.AssertAsync(decimals, HttpStatusCode.BadRequest, "common.validation_failed");

        using var badPct = await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{sam.Id}/components",
            new
            {
                salaryComponentId = active,
                calculation = "percentage",
                percentage = 100.01m,
            },
            Ct
        );
        await Problems.AssertAsync(badPct, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "COMP-26")]
    public async Task Pay_list_computes_totals_excludes_ended_and_respects_visibility()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Morgan Manager");
        var report = await org.AddPersonAsync(Ct, "Riley Report", manager: manager);
        var ended = await org.AddPersonAsync(Ct, "Eli Ended", joiningDate: org.Today.AddDays(-10));
        var plainAdmin = await org.AddPersonAsync(Ct, "Avery Admin", admin: true);
        await org.EndEmploymentAsync(ended, org.Today.AddDays(-2), Ct);
        var bonus = await org.AddSalaryComponentAsync("Bonus", SalaryComponentKind.Earning, ct: Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        await holder.PutAsJsonAsync(
            $"/api/v1/pay-structures/{report.Id}",
            new { basicSalary = 5_000m, paymentMethod = "bankTransfer" },
            Ct
        );
        await holder.PostAsJsonAsync(
            $"/api/v1/pay-structures/{report.Id}/components",
            new
            {
                salaryComponentId = bonus,
                calculation = "flat",
                amount = 500m,
            },
            Ct
        );

        var list = await holder.GetFromJsonAsync<PagedResponse<ListPayStructures.Item>>(
            "/api/v1/pay-structures?sort=-netPay",
            CompensationBuilders.Json,
            Ct
        );
        Assert.DoesNotContain(list!.Items, i => i.Id == ended.Id);
        Assert.Equal(
            (report.Id, 5_500m, 5_500m),
            (list.Items[0].Id, list.Items[0].GrossPay, list.Items[0].NetPay)
        );
        Assert.True(list.Items[0].Can.Edit);
        Assert.False(list.Items.Single(i => i.Id == org.Admin.Id).Can.Edit);

        await AssertVisibilityBoundariesAsync(report, manager, plainAdmin);
    }

    private static async Task AssertVisibilityBoundariesAsync(
        TestPerson report,
        TestPerson manager,
        TestPerson plainAdmin
    )
    {
        using var reportClient = await AuthedClient.ForAsync(report, Ct);
        var own = await reportClient.GetFromJsonAsync<PayStructureResponse>(
            "/api/v1/me/pay",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal((5_000m, false), (own!.BasicSalary, own.Can.Edit));

        using var managerClient = await AuthedClient.ForAsync(manager, Ct);
        await Problems.AssertAsync(
            await managerClient.GetAsync($"/api/v1/pay-structures/{report.Id}", Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );

        using var plainAdminClient = await AuthedClient.ForAsync(plainAdmin, Ct);
        await Problems.AssertAsync(
            await plainAdminClient.GetAsync($"/api/v1/pay-structures/{report.Id}", Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );
    }

    private static async Task AssertAuditHasNoAmountsAsync(
        TestOrganization org,
        Guid employeeId,
        int expectedCount
    )
    {
        var events = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == employeeId && e.Action == "compensation.updated")
                .ToListAsync(Ct)
        );
        Assert.Equal(expectedCount, events.Count);
        Assert.All(events, e =>
        {
            Assert.NotNull(e.Changes);
            Assert.DoesNotContain("4000", e.Changes, StringComparison.Ordinal);
            Assert.DoesNotContain("800", e.Changes, StringComparison.Ordinal);
            Assert.DoesNotContain("900", e.Changes, StringComparison.Ordinal);
            Assert.DoesNotContain("cash", e.Changes, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\"from\"", e.Changes, StringComparison.Ordinal);
            Assert.DoesNotContain("\"to\"", e.Changes, StringComparison.Ordinal);
        });
    }
}
