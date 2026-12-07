using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Organization;

/// <summary>
/// Assigning people to a department (02-rules/organization.md ORG-22, ORG-24), split from
/// <see cref="DepartmentsEndpointsTests"/> by use case (TEST-07).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AssignPeopleToDepartmentTests(TestHost host)
{
    private const string Departments = "/api/v1/departments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ORG-22")]
    [Trait("Req", "ORG-24")]
    public async Task Admin_moves_people_and_each_move_is_audited_with_the_old_department()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sales = await org.AddDepartmentAsync("Sales", Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        var mover = await org.AddPersonAsync(Ct, "Mo Mover");
        var newcomer = await org.AddPersonAsync(Ct, "Nia New");
        var stayer = await org.AddPersonAsync(Ct, "Sta Stayer");
        await org.PlaceInDepartmentAsync(mover, sales, Ct);
        await org.PlaceInDepartmentAsync(stayer, research, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Departments}/{research}/assign",
            new { employeeIds = new[] { mover.Id, newcomer.Id, stayer.Id } },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var departments = await org.ReadAsync(db =>
            db.Set<Employee>()
                .Where(e => e.Id == mover.Id || e.Id == newcomer.Id || e.Id == stayer.Id)
                .Select(e => e.DepartmentId)
                .Distinct()
                .ToListAsync(Ct)
        );
        Assert.Equal([research], departments);
        var events = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.Action == "employee.updated")
                .Select(e => new { e.EntityId, e.Changes })
                .ToListAsync(Ct)
        );
        // The person already in Research is not touched, so nothing is recorded for them.
        Assert.Equal(
            [(mover.Id, "Sales", "Research"), (newcomer.Id, null, "Research")],
            events
                .Select(e =>
                {
                    var change = JsonElement.Parse(e.Changes!)[0];
                    Assert.Equal("department", change.GetProperty("field").GetString());
                    return (
                        e.EntityId,
                        change.GetProperty("from").GetString(),
                        change.GetProperty("to").GetString()
                    );
                })
                .OrderBy(e => e.Item2 is null)
        );
    }

    [Fact]
    [Trait("Req", "ORG-25")]
    public async Task Assigned_people_count_in_the_department_list()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        var person = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Departments}/{research}/assign",
            new { employeeIds = new[] { person.Id, org.Admin.Id } },
            Ct
        );
        var list = await admin.GetFromJsonAsync<JsonElement>($"{Departments}?q=Research", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(2, list.GetProperty("items")[0].GetProperty("peopleCount").GetInt32());
    }

    [Fact]
    [Trait("Req", "ORG-22")]
    public async Task An_unknown_person_is_an_invalid_reference_and_nobody_moves()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        var person = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Departments}/{research}/assign",
            new { employeeIds = new[] { person.Id, Guid.NewGuid() } },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "common.invalid_reference"
        );
        Assert.Null(
            await org.ReadAsync(db =>
                db.Set<Employee>()
                    .Where(e => e.Id == person.Id)
                    .Select(e => e.DepartmentId)
                    .SingleAsync(Ct)
            )
        );
    }

    [Fact]
    [Trait("Req", "ORG-22")]
    public async Task An_empty_list_is_a_validation_error_and_an_unknown_department_is_not_found()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var empty = await admin.PostAsJsonAsync(
            $"{Departments}/{research}/assign",
            new { employeeIds = Array.Empty<Guid>() },
            Ct
        );
        using var unknown = await admin.PostAsJsonAsync(
            $"{Departments}/{Guid.NewGuid()}/assign",
            new { employeeIds = new[] { org.Admin.Id } },
            Ct
        );

        await Problems.AssertAsync(empty, HttpStatusCode.BadRequest, "common.validation_failed");
        await Problems.AssertAsync(unknown, HttpStatusCode.NotFound, "common.not_found");
    }

    [Fact]
    [Trait("Req", "ORG-22")]
    public async Task An_employee_cannot_assign_people()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var research = await org.AddDepartmentAsync("Research", Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);

        using var response = await client.PostAsJsonAsync(
            $"{Departments}/{research}/assign",
            new { employeeIds = new[] { sam.Id } },
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }
}
