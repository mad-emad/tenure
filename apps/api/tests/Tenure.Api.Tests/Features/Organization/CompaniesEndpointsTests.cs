using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Files;
using Tenure.Api.Features.Organization.Companies;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// Adding, reading and editing companies and their logos (02-rules/organization.md ORG-10,
/// ORG-11, ORG-14). Who may call each endpoint is proven for every caller by
/// <see cref="OrganizationAccessMatrix"/>. The list and export are in
/// <see cref="ListCompaniesTests"/>, deleting in <see cref="DeleteCompanyTests"/>.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class CompaniesEndpointsTests(TestHost host)
{
    private const string Companies = "/api/v1/companies";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-10")]
    [Trait("Req", "ORG-14")]
    public async Task Admin_adds_a_company_with_every_field_under_a_parent()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync(
            Companies,
            new
            {
                name = " Northwind Ltd. ",
                legalName = "Northwind Trading Limited",
                registrationNumber = "CR-1234",
                parentCompanyId = org.CompanyId,
                establishedOn = org.Today.AddYears(-3),
                businessType = "Private limited company",
                sector = "Retail",
                businessDescription = "Online shop",
                country = "United Kingdom",
                region = "England",
                city = "Leeds",
                address = "100 Example Street",
                postalCode = "LS1 1AA",
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var company = await created.Content.ReadFromJsonAsync<CompanyResponse>(Ct);
        Assert.Equal($"{Companies}/{company!.Id}", created.Headers.Location?.OriginalString);
        Assert.Equal("Northwind Ltd.", company.Name);
        Assert.Equal("Northwind Trading Limited", company.LegalName);
        Assert.Equal(org.CompanyId, company.ParentCompany?.Id);
        Assert.Equal(org.Today.AddYears(-3), company.EstablishedOn);
        Assert.Equal(
            ("Leeds", "LS1 1AA", 0),
            (company.City, company.PostalCode, company.PeopleCount)
        );
        Assert.Null(company.LogoUrl);
        Assert.Equal(["company.created"], await ActionsAsync(org, company.Id));
    }

    [Fact]
    [Trait("Req", "ORG-10")]
    [Trait("Req", "X-82")]
    public async Task A_name_differing_only_in_case_and_spaces_is_a_conflict_on_the_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddCompanyAsync("Northstar Labs", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Companies,
            new { name = "northstar labs " },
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
    [Trait("Req", "ORG-10")]
    public async Task A_date_of_establishment_after_today_is_a_validation_error()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Companies,
            new { name = "Futureco", establishedOn = org.Today.AddDays(1) },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("establishedOn", out _));
    }

    [Theory]
    [Trait("Req", "ORG-10")]
    [InlineData("name", 101)]
    [InlineData("legalName", 201)]
    [InlineData("businessDescription", 101)]
    [InlineData("postalCode", 21)]
    public async Task A_field_over_its_length_is_a_validation_error(string field, int length)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["name"] = "Longco",
            [field] = new string('a', length),
        };

        using var response = await admin.PostAsJsonAsync(Companies, body, Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    [Trait("Req", "ORG-11")]
    public async Task A_parent_of_another_organization_or_unknown_is_an_invalid_reference()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Companies,
            new { name = "Orphan", parentCompanyId = Guid.NewGuid() },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "common.invalid_reference"
        );
    }

    [Fact]
    [Trait("Req", "ORG-11")]
    public async Task A_company_cannot_be_its_own_parent()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Companies}/{org.CompanyId}",
            new { name = "Head office", parentCompanyId = org.CompanyId },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "organization.hierarchy_cycle"
        );
    }

    [Fact]
    [Trait("Req", "ORG-11")]
    public async Task A_parent_that_would_close_a_loop_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        // Holding ← Middle ← Leaf; making Leaf the parent of Holding closes the loop.
        var holding = await org.AddCompanyAsync("Holding", Ct);
        var middle = await org.AddCompanyAsync("Middle", Ct, parentId: holding);
        var leaf = await org.AddCompanyAsync("Leaf", Ct, parentId: middle);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var refused = await admin.PutAsJsonAsync(
            $"{Companies}/{holding}",
            new { name = "Holding", parentCompanyId = leaf },
            Ct
        );
        using var allowed = await admin.PutAsJsonAsync(
            $"{Companies}/{leaf}",
            new { name = "Leaf", parentCompanyId = holding },
            Ct
        );

        await Problems.AssertAsync(
            refused,
            HttpStatusCode.UnprocessableEntity,
            "organization.hierarchy_cycle"
        );
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    [Trait("Req", "ORG-10")]
    [Trait("Req", "ACT-01")]
    public async Task An_edit_records_each_changed_field_with_the_parent_by_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var parent = await org.AddCompanyAsync("Parentco", Ct);
        var id = await org.AddCompanyAsync("Childco", Ct, legalName: "Childco Ltd");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Companies}/{id}",
            new
            {
                name = "Childco",
                legalName = "Childco Limited",
                parentCompanyId = parent,
                city = "Oslo",
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var company = await response.Content.ReadFromJsonAsync<CompanyResponse>(Ct);
        Assert.Equal(new CompanyReference(parent, "Parentco"), company!.ParentCompany);
        var changes = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == id && e.Action == "company.updated")
                .Select(e => e.Changes)
                .SingleAsync(Ct)
        );
        Assert.Equal(
            [
                ("legalName", "Childco Ltd", "Childco Limited"),
                ("parentCompany", null, "Parentco"),
                ("city", "", "Oslo"),
            ],
            JsonElement
                .Parse(changes!)
                .EnumerateArray()
                .Select(c =>
                    (
                        c.GetProperty("field").GetString(),
                        c.GetProperty("from").GetString(),
                        c.GetProperty("to").GetString()
                    )
                )
        );
    }

    [Fact]
    [Trait("Req", "ORG-14")]
    public async Task Anyone_signed_in_reads_company_names_and_parents_but_not_the_record()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var child = await org.AddCompanyAsync("Childco", Ct, parentId: org.CompanyId);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        var options = await sam.GetFromJsonAsync<List<ListCompanyOptions.Item>>(
            $"{Companies}/options",
            Ct
        );
        using var record = await sam.GetAsync($"{Companies}/{child}", Ct);

        Assert.Contains(new ListCompanyOptions.Item(child, "Childco", org.CompanyId), options!);
        Assert.Equal(2, options!.Count);
        await Problems.AssertAsync(record, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "ORG-16")]
    public async Task The_record_counts_people_whose_employment_has_not_ended()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var leaver = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddYears(-1));
        await org.AddPersonAsync(Ct);
        await org.EndEmploymentAsync(leaver, org.Today.AddDays(-1), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var company = await admin.GetFromJsonAsync<CompanyResponse>(
            $"{Companies}/{org.CompanyId}",
            Ct
        );

        // The Admin and one other person; the person who left yesterday does not count.
        Assert.Equal(2, company!.PeopleCount);
    }

    [Fact]
    [Trait("Req", "ORG-10")]
    public async Task Admin_uploads_and_removes_a_company_logo()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var uploaded = await admin.PutAsync(
            $"{Companies}/{org.CompanyId}/logo",
            ImageForms.Picture(),
            Ct
        );
        using var removed = await admin.DeleteAsync($"{Companies}/{org.CompanyId}/logo", Ct);

        var company = await uploaded.Content.ReadFromJsonAsync<CompanyResponse>(Ct);
        Assert.StartsWith("/api/v1/files/", company!.LogoUrl, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(
            0,
            await org.ReadAsync(db =>
                db.Set<StoredFile>().CountAsync(f => f.OwnerKind == FileOwnerKind.CompanyLogo, Ct)
            )
        );
    }

    private static Task<List<string>> ActionsAsync(TestOrganization org, Guid id) =>
        org.ReadAsync(db =>
            db.Set<AuditEvent>().Where(e => e.EntityId == id).Select(e => e.Action).ToListAsync(Ct)
        );
}
