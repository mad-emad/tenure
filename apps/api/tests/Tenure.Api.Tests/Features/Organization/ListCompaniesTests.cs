using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Companies;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The company list and its export (02-rules/organization.md ORG-16, X-50 to X-55), split from
/// <see cref="CompaniesEndpointsTests"/> by use case (TEST-07).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ListCompaniesTests(TestHost host)
{
    private const string Companies = "/api/v1/companies";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-16")]
    public async Task The_list_is_sorted_by_name_and_counts_people_whose_employment_has_not_ended()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var beta = await org.AddCompanyAsync("Beta", Ct, parentId: org.CompanyId);
        var alpha = await org.AddCompanyAsync("Alpha", Ct);
        var joined = org.Today.AddYears(-1);
        var stays = await org.AddPersonAsync(Ct);
        var leaves = await org.AddPersonAsync(Ct, "Lee Leaver", joiningDate: joined);
        var lastDay = await org.AddPersonAsync(Ct, "Tia Today", joiningDate: joined);
        await org.PlaceInCompanyAsync(stays, beta, Ct);
        await org.PlaceInCompanyAsync(leaves, beta, Ct);
        await org.PlaceInCompanyAsync(lastDay, beta, Ct);
        await org.EndEmploymentAsync(leaves, org.Today.AddDays(-1), Ct);
        // A person whose last day is today has not ended yet (DM-41).
        await org.EndEmploymentAsync(lastDay, org.Today, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var page = await ListAsync(admin, "");

        Assert.Equal(3, page.Total);
        Assert.Equal(
            ["Alpha", "Beta"],
            page.Items.Take(2).Select(c => c.Name),
            StringComparer.Ordinal
        );
        var row = page.Items.Single(c => c.Id == beta);
        Assert.Equal(2, row.PeopleCount);
        Assert.Equal(org.CompanyId, row.ParentCompany?.Id);
        Assert.Null(page.Items.Single(c => c.Id == alpha).ParentCompany);
    }

    [Theory]
    [Trait("Req", "ORG-16")]
    [InlineData("north")]
    [InlineData("TRADING")]
    [InlineData("cr-77")]
    public async Task Search_matches_the_name_legal_name_and_identification_number(string q)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var match = await org.AddCompanyAsync(
            "Northwind",
            Ct,
            legalName: "Northwind Trading Ltd",
            registrationNumber: "CR-77"
        );
        await org.AddCompanyAsync("Southpaw", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var page = await ListAsync(admin, $"?q={q}");

        Assert.Equal([match], page.Items.Select(c => c.Id));
    }

    [Fact]
    [Trait("Req", "ORG-16")]
    public async Task The_list_filters_by_parent_company_and_sorts_by_legal_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var first = await org.AddCompanyAsync("Zulu", Ct, org.CompanyId, legalName: "A Zulu Ltd");
        var second = await org.AddCompanyAsync(
            "Yankee",
            Ct,
            org.CompanyId,
            legalName: "B Yankee Ltd"
        );
        await org.AddCompanyAsync("Orphan", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var page = await ListAsync(admin, $"?parentCompanyId={org.CompanyId}&sort=legalName");

        Assert.Equal([first, second], page.Items.Select(c => c.Id));
    }

    [Fact]
    [Trait("Req", "ORG-14")]
    public async Task An_employee_cannot_list_or_export_companies()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var list = await sam.GetAsync(Companies, Ct);
        using var export = await sam.GetAsync($"{Companies}/export?format=Csv", Ct);

        await Problems.AssertAsync(list, HttpStatusCode.Forbidden, "common.forbidden");
        await Problems.AssertAsync(export, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "X-51")]
    [Trait("Req", "X-55")]
    public async Task The_csv_export_holds_the_searched_rows_and_is_recorded_with_its_count()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddCompanyAsync("Northwind", Ct, org.CompanyId, registrationNumber: "CR-9");
        await org.AddCompanyAsync("Southpaw", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"{Companies}/export?format=Csv&q=north", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            $"companies-{org.Today:yyyy-MM-dd}.csv",
            response.Content.Headers.ContentDisposition?.FileNameStar
        );
        var lines = (await response.Content.ReadAsStringAsync(Ct))
            .TrimStart('﻿')
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal("Name,Legal name,Identification number,Parent company,People", lines[0]);
        Assert.Single(lines, l =>
            l.StartsWith("Northwind,,CR-9,Company ", StringComparison.Ordinal)
        );
        Assert.Equal(2, lines.Length);
        var note = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == org.Id && e.Action == "organization.exported")
                .Select(e => e.Note)
                .SingleAsync(Ct)
        );
        Assert.Equal("Companies: 1 rows", note);
    }

    [Fact]
    [Trait("Req", "X-51")]
    public async Task The_excel_export_is_a_workbook()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"{Companies}/export?format=Xlsx", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            response.Content.Headers.ContentType?.MediaType
        );
        // A workbook is a zip file.
        Assert.Equal("PK"u8.ToArray(), (await response.Content.ReadAsByteArrayAsync(Ct))[..2]);
    }

    private static async Task<PagedResponse<ListCompanies.Item>> ListAsync(
        HttpClient client,
        string query
    ) => (await client.GetFromJsonAsync<PagedResponse<ListCompanies.Item>>(Companies + query, Ct))!;
}
