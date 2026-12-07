using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Features.Organization;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The filters of the people list and the directory, and the export that follows the list's
/// filters (02-rules/people.md PPL-60, PPL-61; cross-cutting X-55).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class PeopleFilterTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-61")]
    public async Task The_people_list_and_its_export_filter_by_company_department_and_account_kind()
    {
        var (org, intl, sales) = await RosterAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        (string Filter, string[] Names)[] cases =
        [
            ($"companyId={intl}", ["Ina Intl", "Ivy Intl Sales"]),
            ($"departmentId={sales}", ["Ivy Intl Sales", "Sol Sales"]),
            ("accountKind=admin", ["Ada Admin", "Bo Second Admin"]),
            ($"companyId={intl}&departmentId={sales}", ["Ivy Intl Sales"]),
        ];

        foreach (var (filter, expected) in cases)
        {
            using var listed = await admin.GetAsync($"{Employees}?{filter}", Ct);
            using var exported = await admin.GetAsync(
                $"{Employees}/export?format=csv&{filter}",
                Ct
            );
            var names = (await listed.BodyAsync<PagedResponse<ListEmployees.Item>>())
                .Items.Select(i => i.Name)
                .ToArray();
            var csv = await exported.Content.ReadAsStringAsync(Ct);

            Assert.Equal(expected, names);
            Assert.All(AllNames.Except(names, StringComparer.Ordinal), name =>
                Assert.DoesNotContain(name, csv, StringComparison.Ordinal)
            );
            Assert.All(names, name => Assert.Contains(name, csv, StringComparison.Ordinal));
        }
    }

    [Fact]
    [Trait("Req", "PPL-60")]
    public async Task The_directory_filters_by_company_and_department()
    {
        var (org, intl, sales) = await RosterAsync();
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        using var client = await AuthedClient.ForAsync(sam, Ct);

        using var byCompany = await client.GetAsync($"{Employees}/directory?companyId={intl}", Ct);
        using var byDepartment = await client.GetAsync(
            $"{Employees}/directory?departmentId={sales}",
            Ct
        );

        Assert.Equal(
            ["Ina Intl", "Ivy Intl Sales"],
            (await byCompany.BodyAsync<PagedResponse<EmployeeCard>>())
                .Items.Select(c => c.Name)
                .ToArray()
        );
        Assert.Equal(
            ["Ivy Intl Sales", "Sol Sales"],
            (await byDepartment.BodyAsync<PagedResponse<EmployeeCard>>())
                .Items.Select(c => c.Name)
                .ToArray()
        );
    }

    private static readonly string[] AllNames =
    [
        "Ada Admin",
        "Ina Intl",
        "Ivy Intl Sales",
        "Sol Sales",
        "Bo Second Admin",
    ];

    // Ina is in INTL, Ivy in INTL and Sales, Sol in Sales of the first company, and Bo is a
    // second Admin in neither.
    private async Task<(TestOrganization Org, Guid Intl, Guid Sales)> RosterAsync()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var intl = await org.AddCompanyAsync("INTL", Ct);
        var sales = await org.AddDepartmentAsync("Sales", Ct);
        var ina = await org.AddPersonAsync(Ct, "Ina Intl");
        var ivy = await org.AddPersonAsync(Ct, "Ivy Intl Sales");
        var sol = await org.AddPersonAsync(Ct, "Sol Sales");
        await org.AddPersonAsync(Ct, "Bo Second Admin", admin: true);
        await org.PlaceInCompanyAsync(ina, intl, Ct);
        await org.PlaceInCompanyAsync(ivy, intl, Ct);
        await org.PlaceInDepartmentAsync(ivy, sales, Ct);
        await org.PlaceInDepartmentAsync(sol, sales, Ct);
        return (org, intl, sales);
    }
}
