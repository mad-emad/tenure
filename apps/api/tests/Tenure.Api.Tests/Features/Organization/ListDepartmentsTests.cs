using System.Net;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Departments;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The department list and options (02-rules/organization.md ORG-25, 05-architecture.md API-57 to
/// API-59), split from <see cref="DepartmentsEndpointsTests"/> by use case (TEST-07).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class ListDepartmentsTests(TestHost host)
{
    private const string Departments = "/api/v1/departments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-25")]
    public async Task The_list_counts_the_people_whose_employment_has_not_ended()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        var staying = await org.AddPersonAsync(Ct, "Sam Staff");
        var leaving = await org.AddPersonAsync(
            Ct,
            "Lee Leaving",
            joiningDate: org.Today.AddYears(-1)
        );
        var gone = await org.AddPersonAsync(Ct, "Gil Gone", joiningDate: org.Today.AddYears(-1));
        foreach (var person in new[] { staying, leaving, gone })
        {
            await org.PlaceInDepartmentAsync(person, research, Ct);
        }

        await org.EndEmploymentAsync(leaving, org.Today.AddDays(10), Ct);
        await org.EndEmploymentAsync(gone, org.Today.AddDays(-1), Ct);
        using var sam = await AuthedClient.ForAsync(staying, Ct);

        var list = await ListAsync(sam, "");

        Assert.Equal(2, Assert.Single(list.Items).PeopleCount);
    }

    [Fact]
    [Trait("Req", "ORG-25")]
    [Trait("Req", "X-80")]
    public async Task The_list_is_searched_on_the_name_and_sorted_by_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        foreach (var name in new[] { "Support", "Engineering", "Sales" })
        {
            await org.AddDepartmentAsync(name, Ct);
        }

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var all = await ListAsync(admin, "");
        var searched = await ListAsync(admin, "?q=S&sort=-name");
        var cleaned = await ListAsync(admin, "?q=%20Sal%00");
        var paged = await ListAsync(admin, "?pageSize=2&page=2");

        Assert.Equal(
            ["Engineering", "Sales", "Support"],
            all.Items.Select(d => d.Name),
            StringComparer.Ordinal
        );
        Assert.Equal(
            ["Support", "Sales"],
            searched.Items.Select(d => d.Name),
            StringComparer.Ordinal
        );
        Assert.Equal(2, searched.Total);
        Assert.Equal("Sales", Assert.Single(cleaned.Items).Name);
        Assert.Equal((3, 2, 2), (paged.Total, paged.Page, paged.PageSize));
        Assert.Equal("Support", Assert.Single(paged.Items).Name);
    }

    [Fact]
    [Trait("Req", "API-57")]
    public async Task A_page_size_over_100_is_a_validation_error_on_page_size()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"{Departments}?pageSize=101", Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("pageSize", out _));
    }

    [Fact]
    [Trait("Req", "API-58")]
    public async Task An_unknown_sort_key_is_a_validation_error_on_sort()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.GetAsync($"{Departments}?sort=size", Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Fact]
    [Trait("Req", "API-59")]
    public async Task The_options_list_every_department_sorted_by_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sales = await org.AddDepartmentAsync("Sales", Ct);
        var engineering = await org.AddDepartmentAsync("Engineering", Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        var options = await sam.GetFromJsonAsync<List<ListDepartmentOptions.Item>>(
            $"{Departments}/options",
            Ct
        );

        Assert.Equal([new(engineering, "Engineering"), new(sales, "Sales")], options);
    }

    private static async Task<PagedResponse<ListDepartments.Item>> ListAsync(
        HttpClient client,
        string query
    ) =>
        (
            await client.GetFromJsonAsync<PagedResponse<ListDepartments.Item>>(
                Departments + query,
                Ct
            )
        )!;
}
