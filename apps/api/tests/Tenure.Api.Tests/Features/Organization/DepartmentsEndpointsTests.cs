using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Departments;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// The departments endpoints (02-rules/organization.md ORG-20 to ORG-25). Who may call each one is
/// proven for every caller by the permission matrix (TEST-27, <see cref="OrganizationAccessMatrix"/>).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class DepartmentsEndpointsTests(TestHost host)
{
    private const string Departments = "/api/v1/departments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-24")]
    public async Task Admin_creates_a_department_and_it_appears_in_the_list()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync(
            Departments,
            new { name = "  Research ", description = " Finds out. " },
            Ct
        );

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var department = await created.Content.ReadFromJsonAsync<DepartmentResponse>(Ct);
        Assert.Equal(new DepartmentResponse(department!.Id, "Research", "Finds out."), department);
        Assert.Equal($"{Departments}/{department.Id}", created.Headers.Location?.OriginalString);
        var list = await ListAsync(admin, "");
        Assert.Equal(
            new ListDepartments.Item(department.Id, "Research", "Finds out.", 0),
            Assert.Single(list.Items)
        );
        Assert.Equal(["department.created"], await ActionsAsync(org, department.Id));
    }

    [Fact]
    [Trait("Req", "ORG-24")]
    public async Task An_employee_cannot_create_a_department()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var sam = await AuthedClient.ForAsync(await org.AddPersonAsync(Ct), Ct);

        using var response = await sam.PostAsJsonAsync(Departments, new { name = "Research" }, Ct);

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "ORG-20")]
    public async Task A_name_differing_only_in_case_is_a_conflict_on_the_name_field()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddDepartmentAsync("Research", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Departments,
            new { name = " research " },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("name", problem.GetProperty("field").GetString());
    }

    [Theory]
    [Trait("Req", "ORG-20")]
    [InlineData("   ", "name")]
    [InlineData(null, "name")]
    public async Task A_missing_name_is_a_validation_error_on_the_name_field(
        string? name,
        string key
    )
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(Departments, new { name }, Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty(key, out _));
    }

    [Fact]
    [Trait("Req", "ORG-20")]
    public async Task A_description_over_500_characters_is_a_validation_error()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Departments,
            new { name = "Research", description = new string('a', 501) },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("description", out _));
    }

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

    [Fact]
    [Trait("Req", "ACT-01")]
    public async Task Admin_edits_a_department_and_the_event_lists_the_changed_fields()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct, "Old words");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Departments}/{id}",
            new { name = "Research and Development", description = "Old words" },
            Ct
        );

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var read = await admin.GetFromJsonAsync<DepartmentResponse>($"{Departments}/{id}", Ct);
        Assert.Equal(new DepartmentResponse(id, "Research and Development", "Old words"), read);
        var changes = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == id && e.Action == "department.updated")
                .Select(e => e.Changes)
                .SingleAsync(Ct)
        );
        var change = Assert.Single(JsonElement.Parse(changes!).EnumerateArray());
        Assert.Equal("name", change.GetProperty("field").GetString());
        Assert.Equal("Research", change.GetProperty("from").GetString());
        Assert.Equal("Research and Development", change.GetProperty("to").GetString());
    }

    [Fact]
    [Trait("Req", "ORG-20")]
    public async Task A_rename_to_another_departments_name_is_a_conflict_but_a_change_of_case_is_not()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddDepartmentAsync("Sales", Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var taken = await admin.PutAsJsonAsync(
            $"{Departments}/{id}",
            new { name = "SALES" },
            Ct
        );
        using var recased = await admin.PutAsJsonAsync(
            $"{Departments}/{id}",
            new { name = "RESEARCH" },
            Ct
        );

        var problem = await Problems.AssertAsync(taken, HttpStatusCode.Conflict, "common.conflict");
        Assert.Equal("name", problem.GetProperty("field").GetString());
        Assert.Equal(HttpStatusCode.OK, recased.StatusCode);
    }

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
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.DeleteAsync($"{Departments}/{id}", Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        Assert.Equal([("Employee", 1)], References(problem));
    }

    [Fact]
    [Trait("Req", "ORG-23")]
    public async Task A_department_a_leave_policy_audience_lists_cannot_be_deleted_with_nobody_in_it()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        await org.AddLeavePolicyForAsync(id, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.DeleteAsync($"{Departments}/{id}", Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        Assert.Equal([("LeavePolicy", 1)], References(problem));
    }

    [Fact]
    [Trait("Req", "ORG-23")]
    public async Task A_department_a_candidate_or_an_announcement_names_cannot_be_deleted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = await org.AddDepartmentAsync("Research", Ct);
        await org.AddCandidateAsync(id, Ct);
        await org.AddAnnouncementForAsync(id, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.DeleteAsync($"{Departments}/{id}", Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        Assert.Equal([("Candidate", 1), ("Announcement", 1)], References(problem));
    }

    [Fact]
    [Trait("Req", "ISO-09")]
    public async Task Another_organizations_department_is_not_found()
    {
        var api = await host.ApiAsync();
        var other = await TestOrganization.CreateAsync(api, Ct);
        var theirs = await other.AddDepartmentAsync("Research", Ct);
        var org = await TestOrganization.CreateAsync(api, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var read = await admin.GetAsync($"{Departments}/{theirs}", Ct);
        using var edit = await admin.PutAsJsonAsync(
            $"{Departments}/{theirs}",
            new { name = "Mine" },
            Ct
        );
        using var delete = await admin.DeleteAsync($"{Departments}/{theirs}", Ct);
        var list = await ListAsync(admin, "");

        await Problems.AssertAsync(read, HttpStatusCode.NotFound, "common.not_found");
        await Problems.AssertAsync(edit, HttpStatusCode.NotFound, "common.not_found");
        await Problems.AssertAsync(delete, HttpStatusCode.NotFound, "common.not_found");
        Assert.Empty(list.Items);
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

    private static Task<List<string>> ActionsAsync(TestOrganization org, Guid id) =>
        org.ReadAsync(db =>
            db.Set<AuditEvent>().Where(e => e.EntityId == id).Select(e => e.Action).ToListAsync(Ct)
        );

    private static IEnumerable<(string, int)> References(JsonElement problem) =>
        problem
            .GetProperty("references")
            .EnumerateArray()
            .Select(r =>
                (r.GetProperty("entityType").GetString()!, r.GetProperty("count").GetInt32())
            );
}
