using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.SalaryComponents;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>Salary component catalogue endpoints (COMP-01 to COMP-05, X-82).</summary>
[Trait("Kind", "Integration")]
public sealed class SalaryComponentsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "COMP-01")]
    public async Task Holder_creates_lists_updates_and_deletes_components_and_audits_each()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await holder.PostAsJsonAsync(
            "/api/v1/salary-components",
            new
            {
                name = "Housing allowance",
                description = "Monthly housing",
                kind = "earning",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var component = await created.Content.ReadFromJsonAsync<SalaryComponentResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.True(component!.IsActive);

        var filtered = await holder.GetFromJsonAsync<PagedResponse<SalaryComponentResponse>>(
            "/api/v1/salary-components?kind=earning&q=hous&sort=name",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Single(filtered!.Items);

        using var updated = await holder.PutAsJsonAsync(
            $"/api/v1/salary-components/{component.Id}",
            new
            {
                name = "Housing stipend",
                description = "Updated",
                kind = "benefit",
                isActive = false,
            },
            Ct
        );
        var after = await updated.Content.ReadFromJsonAsync<SalaryComponentResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal((SalaryComponentKind.Benefit, false), (after!.Kind, after.IsActive));

        // COMP-04: switched-off component is hidden from options.
        var options = await holder.GetFromJsonAsync<List<ListSalaryComponentOptions.Item>>(
            "/api/v1/salary-components/options",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Empty(options!);

        using var deleted = await holder.DeleteAsync(
            $"/api/v1/salary-components/{component.Id}",
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await AssertAuditTrailAsync(org, component.Id);
    }

    [Fact]
    [Trait("Req", "COMP-02")]
    public async Task Regular_admin_reads_catalogue_but_cannot_change_it()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddSalaryComponentAsync(
            "Pension",
            SalaryComponentKind.Deduction,
            ct: Ct
        );
        var regularAdmin = await org.AddPersonAsync(Ct, "Avery Admin", admin: true);
        using var client = await AuthedClient.ForAsync(regularAdmin, Ct);

        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync("/api/v1/salary-components", Ct)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await client.GetAsync("/api/v1/salary-components/options", Ct)).StatusCode
        );

        using var create = await client.PostAsJsonAsync(
            "/api/v1/salary-components",
            new { name = "Other", kind = "earning" },
            Ct
        );
        await Problems.AssertAsync(create, HttpStatusCode.Forbidden, "common.forbidden");

        using var remove = await client.DeleteAsync($"/api/v1/salary-components/{id}", Ct);
        await Problems.AssertAsync(remove, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "X-82")]
    public async Task Duplicate_name_ignoring_case_returns_conflict_on_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddSalaryComponentAsync("Housing allowance", ct: Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await holder.PostAsJsonAsync(
            "/api/v1/salary-components",
            new { name = "  HOUSING ALLOWANCE ", kind = "earning" },
            Ct
        );
        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("name", problem.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "COMP-03")]
    public async Task Assigned_component_refuses_kind_change_and_delete_with_people_count()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var id = await org.AddSalaryComponentAsync(
            "Transport",
            SalaryComponentKind.Earning,
            ct: Ct
        );
        await org.AssignFlatComponentAsync(sam, id, 150m, Ct);
        using var holder = await AuthedClient.ForAsync(org.Admin, Ct);

        using var kindChange = await holder.PutAsJsonAsync(
            $"/api/v1/salary-components/{id}",
            new
            {
                name = "Transport",
                description = "",
                kind = "deduction",
                isActive = true,
            },
            Ct
        );
        var kindProblem = await Problems.AssertAsync(
            kindChange,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        Assert.Equal(
            "Employee",
            kindProblem.GetProperty("references")[0].GetProperty("entityType").GetString()
        );
        Assert.Equal(1, kindProblem.GetProperty("references")[0].GetProperty("count").GetInt32());

        // COMP-04: switching off is still allowed while assigned.
        using var deactivate = await holder.PutAsJsonAsync(
            $"/api/v1/salary-components/{id}",
            new
            {
                name = "Transport",
                description = "",
                kind = "earning",
                isActive = false,
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        // COMP-05: deleting while assigned is refused with the count of people.
        using var delete = await holder.DeleteAsync($"/api/v1/salary-components/{id}", Ct);
        var deleteProblem = await Problems.AssertAsync(
            delete,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        Assert.Equal(
            "Employee",
            deleteProblem.GetProperty("references")[0].GetProperty("entityType").GetString()
        );
    }

    [Theory]
    [InlineData("isActive", false)]
    [InlineData("-isActive", true)]
    [Trait("Req", "API-58")]
    public async Task Availability_sorts_both_directions(string sort, bool firstIsActive)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddSalaryComponentAsync("Active", ct: Ct);
        await org.AddSalaryComponentAsync("Paused", isActive: false, ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"/api/v1/salary-components?sort={sort}", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponse<SalaryComponentResponse>>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal([firstIsActive, !firstIsActive], page!.Items.Select(item => item.IsActive));
    }

    private static async Task AssertAuditTrailAsync(TestOrganization org, Guid componentId)
    {
        var actions = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == componentId)
                .OrderBy(e => e.OccurredAt)
                .ThenBy(e => e.Id)
                .Select(e => e.Action)
                .ToListAsync(Ct)
        );
        Assert.Equal(
            ["salary-component.created", "salary-component.updated", "salary-component.deleted"],
            actions
        );
    }
}
