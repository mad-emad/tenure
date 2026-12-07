using Tenure.Api.Features.Organization.OrgChart;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The organization chart (02-rules/organization.md ORG-33, ORG-36 to ORG-38). Anyone signed in
/// reads it (ORG-37); <see cref="OrganizationAccessMatrix"/> proves it per caller.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class OrgChartTests(TestHost host)
{
    private const string OrgChart = "/api/v1/org-chart";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-36")]
    [Trait("Req", "ORG-33")]
    public async Task The_chart_places_each_person_under_their_manager_with_their_direct_reports()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var ana = await org.AddPersonAsync(Ct, "Ana Root");
        var ben = await org.AddPersonAsync(Ct, "Ben Middle", manager: ana);
        var chen = await org.AddPersonAsync(Ct, "Chen Leaf", manager: ben);
        var dia = await org.AddPersonAsync(Ct, "Dia Leaf", manager: ben);
        using var client = await AuthedClient.ForAsync(chen, Ct);

        var nodes = await ReadAsync(client, "");

        Assert.Equal(
            [
                ("Ada Admin", null, 0),
                ("Ana Root", null, 1),
                ("Ben Middle", ana.Id, 2),
                ("Chen Leaf", ben.Id, 0),
                ("Dia Leaf", ben.Id, 0),
            ],
            nodes.Select(n => (n.Name, n.ManagerId, n.DirectReports))
        );
        Assert.Equal(dia.Id, nodes[^1].Id);
    }

    [Fact]
    [Trait("Req", "ORG-36")]
    [Trait("Req", "ORG-33")]
    public async Task People_who_left_are_left_out_and_their_reports_become_roots()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var gone = await org.AddPersonAsync(Ct, "Gil Gone", joiningDate: org.Today.AddYears(-1));
        var orphan = await org.AddPersonAsync(Ct, "Oli Orphan", manager: gone);
        await org.AddPersonAsync(Ct, "Iva Invited", manager: orphan, activated: false);
        await org.EndEmploymentAsync(gone, org.Today.AddDays(-1), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var nodes = await ReadAsync(admin, "");

        Assert.Equal(
            [("Ada Admin", null, 0), ("Iva Invited", orphan.Id, 0), ("Oli Orphan", null, 1)],
            nodes.Select(n => (n.Name, n.ManagerId, n.DirectReports))
        );
    }

    [Fact]
    [Trait("Req", "ORG-37")]
    public async Task A_department_filter_shows_its_people_with_the_top_ones_as_roots()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        var ana = await org.AddPersonAsync(Ct, "Ana Root");
        var ben = await org.AddPersonAsync(Ct, "Ben Middle", manager: ana);
        var chen = await org.AddPersonAsync(Ct, "Chen Leaf", manager: ben);
        await org.PlaceInDepartmentAsync(ben, research, Ct);
        await org.PlaceInDepartmentAsync(chen, research, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var nodes = await ReadAsync(admin, $"?departmentId={research}");

        Assert.Equal(
            [("Ben Middle", null, 1, "Research"), ("Chen Leaf", ben.Id, 0, "Research")],
            nodes.Select(n => (n.Name, n.ManagerId, n.DirectReports, n.Department))
        );
    }

    [Fact]
    [Trait("Req", "ORG-37")]
    public async Task A_company_filter_shows_only_that_companys_people()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var other = await org.AddCompanyAsync("Other", Ct);
        var person = await org.AddPersonAsync(Ct, "Oda Other");
        await org.PlaceInCompanyAsync(person, other, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var inOther = await ReadAsync(admin, $"?companyId={other}");
        var inFirst = await ReadAsync(admin, $"?companyId={org.CompanyId}");

        Assert.Equal([person.Id], inOther.Select(n => n.Id));
        Assert.Equal([org.Admin.Id], inFirst.Select(n => n.Id));
    }

    private static async Task<List<GetOrgChart.Node>> ReadAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<List<GetOrgChart.Node>>(OrgChart + query, Ct))!;
}
