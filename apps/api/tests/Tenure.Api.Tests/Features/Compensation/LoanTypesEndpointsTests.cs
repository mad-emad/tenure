using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Compensation.LoanTypes;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Compensation;

/// <summary>Loan type catalogue endpoints (LOAN-01 to LOAN-03, X-82).</summary>
[Trait("Kind", "Integration")]
public sealed class LoanTypesEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "LOAN-01")]
    public async Task Admin_manages_loan_types_and_employees_read_active_options()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var staff = await AuthedClient.ForAsync(sam, Ct);

        using var created = await admin.PostAsJsonAsync(
            "/api/v1/loan-types",
            new { name = "Salary advance", description = "Early salary" },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var type = await created.Content.ReadFromJsonAsync<LoanTypeResponse>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.True(type!.IsActive);

        var options = await staff.GetFromJsonAsync<List<ListLoanTypeOptions.Item>>(
            "/api/v1/loan-types/options",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Single(options!);

        // LOAN-02: switching off hides it from options.
        await admin.PutAsJsonAsync(
            $"/api/v1/loan-types/{type.Id}",
            new
            {
                name = "Salary advance",
                description = "Paused",
                isActive = false,
            },
            Ct
        );
        var after = await staff.GetFromJsonAsync<List<ListLoanTypeOptions.Item>>(
            "/api/v1/loan-types/options",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Empty(after!);

        using var deleted = await admin.DeleteAsync($"/api/v1/loan-types/{type.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await AssertAuditTrailAsync(org, type.Id);
    }

    [Fact]
    [Trait("Req", "X-82")]
    public async Task Duplicate_loan_type_name_ignoring_case_is_conflict()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var duplicate = await admin.PostAsJsonAsync(
            "/api/v1/loan-types",
            new { name = "PERSONAL LOAN" },
            Ct
        );
        var problem = await Problems.AssertAsync(
            duplicate,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("name", problem.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "LOAN-03")]
    public async Task Loan_type_in_use_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var typeId = await org.AddLoanTypeAsync("Personal loan", ct: Ct);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(new Loan(sam.Id, typeId, 1_000m, "Repair"));
                return Task.CompletedTask;
            },
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var delete = await admin.DeleteAsync($"/api/v1/loan-types/{typeId}", Ct);
        var problem = await Problems.AssertAsync(delete, HttpStatusCode.Conflict, "common.in_use");
        Assert.Equal(
            "Loan",
            problem.GetProperty("references")[0].GetProperty("entityType").GetString()
        );
        Assert.Equal(1, problem.GetProperty("references")[0].GetProperty("count").GetInt32());

        var list = await admin.GetFromJsonAsync<PagedResponse<LoanTypeResponse>>(
            "/api/v1/loan-types?q=pers",
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal(1, Assert.Single(list!.Items).LoanCount);
    }

    [Theory]
    [InlineData("isActive", false)]
    [InlineData("-isActive", true)]
    [Trait("Req", "API-58")]
    public async Task Availability_sorts_both_directions(string sort, bool firstIsActive)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddLoanTypeAsync("Active", ct: Ct);
        await org.AddLoanTypeAsync("Paused", isActive: false, ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"/api/v1/loan-types?sort={sort}", Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<PagedResponse<LoanTypeResponse>>(
            CompensationBuilders.Json,
            Ct
        );
        Assert.Equal([firstIsActive, !firstIsActive], page!.Items.Select(item => item.IsActive));
    }

    private static async Task AssertAuditTrailAsync(TestOrganization org, Guid typeId)
    {
        var events = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == typeId)
                .OrderBy(e => e.OccurredAt)
                .ThenBy(e => e.Id)
                .ToListAsync(Ct)
        );
        Assert.Equal(
            ["loan-type.created", "loan-type.updated", "loan-type.deleted"],
            events.Select(e => e.Action).ToList()
        );
        Assert.Equal("Salary advance", events[^1].EntityLabel);
    }
}
