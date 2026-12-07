using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Files;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// Deleting a company: refused while anything refers to it (02-rules/organization.md ORG-12,
/// X-32) and for the last one (ORG-13), split from <see cref="CompaniesEndpointsTests"/> by use
/// case (TEST-07).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class DeleteCompanyTests(TestHost host)
{
    private const string Companies = "/api/v1/companies";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "X-34")]
    [Trait("Req", "DM-102")]
    public async Task Admin_deletes_an_unused_company_with_its_logo_and_comments()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddCompanyAsync("Spare", Ct);
        await org.AddCompanyCommentAsync(id, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var logo = await admin.PutAsync($"{Companies}/{id}/logo", ImageForms.Picture(), Ct);

        using var deleted = await admin.DeleteAsync($"{Companies}/{id}", Ct);
        using var again = await admin.DeleteAsync($"{Companies}/{id}", Ct);

        Assert.Equal(HttpStatusCode.OK, logo.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await Problems.AssertAsync(again, HttpStatusCode.NotFound, "common.not_found");
        var left = await org.ReadAsync(async db =>
            (
                await db.Set<Comment>().CountAsync(c => c.CompanyId == id, Ct),
                await db.Set<StoredFile>().CountAsync(f => f.OwnerId == id, Ct),
                await db.Set<AuditEvent>()
                    .Where(e => e.EntityId == id && e.Action == "company.deleted")
                    .Select(e => e.EntityLabel)
                    .SingleAsync(Ct)
            )
        );
        Assert.Equal((0, 0, "Spare"), left);
    }

    [Fact]
    [Trait("Req", "ORG-13")]
    public async Task The_last_company_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.DeleteAsync($"{Companies}/{org.CompanyId}", Ct);

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "organization.last_company"
        );
    }

    [Fact]
    [Trait("Req", "ORG-12")]
    public async Task A_company_with_people_in_any_state_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddCompanyAsync("Spare", Ct);
        var gone = await org.AddPersonAsync(Ct, "Gil Gone", joiningDate: org.Today.AddYears(-1));
        await org.PlaceInCompanyAsync(gone, id, Ct);
        await org.EndEmploymentAsync(gone, org.Today.AddDays(-30), Ct);

        Assert.Equal([("Employee", 1)], await RefusedReferencesAsync(org, id));
    }

    [Fact]
    [Trait("Req", "ORG-12")]
    public async Task A_company_another_company_names_as_parent_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddCompanyAsync("Holding", Ct);
        await org.AddCompanyAsync("Subsidiary", Ct, parentId: id);

        Assert.Equal([("Company", 1)], await RefusedReferencesAsync(org, id));
    }

    [Fact]
    [Trait("Req", "ORG-14")]
    public async Task An_employee_cannot_delete_a_company()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddCompanyAsync("Spare", Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var response = await sam.DeleteAsync($"{Companies}/{id}", Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }

    // Deletes as the Admin, asserts the in-use refusal, and returns its references in order.
    private static async Task<List<(string, int)>> RefusedReferencesAsync(
        TestOrganization org,
        Guid id
    )
    {
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var response = await admin.DeleteAsync($"{Companies}/{id}", Ct);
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
