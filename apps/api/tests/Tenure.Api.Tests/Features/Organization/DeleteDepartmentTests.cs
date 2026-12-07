using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// Deleting a department, refused while anything refers to it (02-rules/organization.md ORG-23,
/// X-32 to X-34), split from <see cref="DepartmentsEndpointsTests"/> by use case (TEST-07).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class DeleteDepartmentTests(TestHost host)
{
    private const string Departments = "/api/v1/departments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "X-34")]
    public async Task Admin_deletes_an_unused_department_and_the_trail_keeps_its_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var deleted = await admin.DeleteAsync($"{Departments}/{id}", Ct);
        using var again = await admin.DeleteAsync($"{Departments}/{id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await Problems.AssertAsync(again, HttpStatusCode.NotFound, "common.not_found");
        var label = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == id && e.Action == "department.deleted")
                .Select(e => e.EntityLabel)
                .SingleAsync(Ct)
        );
        Assert.Equal("Research", label);
    }

    [Fact]
    [Trait("Req", "ORG-23")]
    public async Task A_department_with_people_in_any_state_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        var gone = await org.AddPersonAsync(Ct, "Gil Gone", joiningDate: org.Today.AddYears(-1));
        await org.PlaceInDepartmentAsync(gone, id, Ct);
        await org.EndEmploymentAsync(gone, org.Today.AddDays(-30), Ct);

        Assert.Equal([("Employee", 1)], await RefusedReferencesAsync(org, id));
    }

    [Fact]
    [Trait("Req", "ORG-23")]
    public async Task A_department_a_leave_policy_audience_lists_cannot_be_deleted_with_nobody_in_it()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        await org.AddLeavePolicyForAsync(id, Ct);

        Assert.Equal([("LeavePolicy", 1)], await RefusedReferencesAsync(org, id));
    }

    [Fact]
    [Trait("Req", "ORG-23")]
    public async Task A_department_a_candidate_or_an_announcement_names_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        await org.AddCandidateAsync(id, Ct);
        await org.AddAnnouncementForAsync(id, Ct);

        Assert.Equal(
            [("Candidate", 1), ("Announcement", 1)],
            await RefusedReferencesAsync(org, id)
        );
    }

    [Fact]
    [Trait("Req", "ORG-23")]
    public async Task A_department_a_job_offer_names_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        await org.AddJobOfferAsync(id, Ct);

        Assert.Equal([("JobOffer", 1)], await RefusedReferencesAsync(org, id));
    }

    // Deletes as the Admin, asserts the in-use refusal, and returns its references in order.
    private static async Task<List<(string, int)>> RefusedReferencesAsync(
        TestOrganization org,
        Guid id
    )
    {
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var response = await admin.DeleteAsync($"{Departments}/{id}", Ct);
        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        return
        [
            .. problem
                .GetProperty("references")
                .EnumerateArray()
                .Select(r =>
                    (r.GetProperty("entityType").GetString()!, r.GetProperty("count").GetInt32())
                ),
        ];
    }
}
