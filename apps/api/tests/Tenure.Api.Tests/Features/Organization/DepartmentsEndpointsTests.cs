using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Departments;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// Adding and editing departments (02-rules/organization.md ORG-20, ORG-24). Who may call each
/// endpoint is proven for every caller by the permission matrix (TEST-27,
/// <see cref="OrganizationAccessMatrix"/>), and another organization's id by the sweep (D75).
/// Reading and deleting are in <see cref="ListDepartmentsTests"/> and
/// <see cref="DeleteDepartmentTests"/>.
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
        var list = await admin.GetFromJsonAsync<PagedResponse<ListDepartments.Item>>(
            Departments,
            Ct
        );
        Assert.Equal(
            new ListDepartments.Item(department.Id, "Research", "Finds out.", 0),
            Assert.Single(list!.Items)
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
    [Trait("Req", "X-80")]
    public async Task Text_is_cleaned_before_it_is_validated_and_stored()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        // 100 characters once cleaned, so it fits only if validation sees the cleaned value.
        var longName = new string('a', 100);

        using var created = await admin.PostAsJsonAsync(
            Departments,
            new { name = $"  {longName}\u0000 ", description = "One\r\nTwo\rThree\u0007\tend " },
            Ct
        );
        var department = await created.Content.ReadFromJsonAsync<DepartmentResponse>(Ct);
        var id = department!.Id;
        using var edited = await admin.PutAsJsonAsync(
            $"{Departments}/{id}",
            new { name = "\u001bR&D\r\n", description = "Line\r\nbreak" },
            Ct
        );

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(new DepartmentResponse(id, longName, "One\nTwo\nThree\tend"), department);
        Assert.Equal(
            new DepartmentResponse(id, "R&D", "Line\nbreak"),
            await edited.Content.ReadFromJsonAsync<DepartmentResponse>(Ct)
        );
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
    [Trait("Req", "X-80")]
    [InlineData("   ")]
    [InlineData("\u0000\r\n\t")]
    [InlineData(null)]
    public async Task A_name_empty_once_cleaned_is_a_validation_error_on_the_name_field(
        string? name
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
        Assert.True(problem.GetProperty("errors").TryGetProperty("name", out _));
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

    private static Task<List<string>> ActionsAsync(TestOrganization org, Guid id) =>
        org.ReadAsync(db =>
            db.Set<AuditEvent>().Where(e => e.EntityId == id).Select(e => e.Action).ToListAsync(Ct)
        );
}
