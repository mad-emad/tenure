using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// An Admin editing a person and their work email (02-rules/people.md PPL-04, PPL-05, PPL-06;
/// organization.md ORG-31; 09-demo.md DEMO-22).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class UpdateEmployeeTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-04")]
    public async Task An_edit_records_only_the_changed_fields_and_hides_private_values()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}",
            Body(org, sam) with
            {
                JobTitle = "Engineer",
                Phone = "+1 202 555 0100",
            },
            Ct
        );
        using var unchanged = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}",
            Body(org, sam) with
            {
                JobTitle = "Engineer",
                Phone = "+1 202 555 0100",
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, unchanged.StatusCode);
        var employee = await org.EmployeeAsync(sam.Id);
        Assert.Equal(("Engineer", "+1 202 555 0100"), (employee.JobTitle, employee.Phone));
        var changes = Assert.Single(
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .Where(e => e.EntityId == sam.Id)
                    .Select(e => e.Changes)
                    .ToListAsync(Ct)
            )
        );
        Assert.Contains("jobTitle", changes, StringComparison.Ordinal);
        Assert.Contains("Engineer", changes, StringComparison.Ordinal);
        Assert.Contains("phone", changes, StringComparison.Ordinal);
        Assert.DoesNotContain("555", changes, StringComparison.Ordinal);
        Assert.DoesNotContain("companyId", changes, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "PPL-04")]
    public async Task A_new_reporting_manager_is_recorded_by_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead");
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}",
            Body(org, sam) with
            {
                ReportingManagerId = lead.Id,
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var changes = Assert.Single(
            await org.ReadAsync(db =>
                db.Set<AuditEvent>()
                    .Where(e => e.EntityId == sam.Id)
                    .Select(e => e.Changes)
                    .ToListAsync(Ct)
            )
        );
        Assert.Contains("reportingManager", changes, StringComparison.Ordinal);
        Assert.Contains("Lee Lead", changes, StringComparison.Ordinal);
        Assert.DoesNotContain(lead.Id.ToString(), changes, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Req", "ORG-31")]
    public async Task A_reporting_line_that_loops_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead");
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: lead);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Employees}/{lead.Id}",
            Body(org, lead) with
            {
                ReportingManagerId = report.Id,
            },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "people.hierarchy_cycle"
        );
    }

    [Fact]
    [Trait("Req", "PPL-06")]
    public async Task A_joining_date_after_a_check_in_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddDays(-30));
        await org.AddAttendanceDayAsync(sam, org.Today.AddDays(-20), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}",
            Body(org, sam) with
            {
                JoiningDate = org.Today.AddDays(-10),
            },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "people.joining_date_after_records"
        );
    }

    [Fact]
    [Trait("Req", "PPL-80")]
    public async Task A_joining_date_after_the_recorded_end_date_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddDays(-30));
        await org.WriteAsync(
            async (_, db) =>
                (await db.Set<Employee>().SingleAsync(e => e.Id == sam.Id, Ct)).EndEmployment(
                    org.Today.AddDays(10),
                    EmploymentEndReason.Resigned
                ),
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}",
            Body(org, sam) with
            {
                JoiningDate = org.Today.AddDays(20),
            },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("joiningDate", out _));
    }

    [Fact]
    [Trait("Req", "SHF-24")]
    public async Task An_earlier_joining_date_moves_the_first_shift_assignment()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today);
        await org.WriteAsync(
            (_, db) => Task.FromResult(db.Add(new ShiftAssignment(sam.Id, shiftId, org.Today, ""))),
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}",
            Body(org, sam) with
            {
                JoiningDate = org.Today.AddDays(-14),
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var assignment = await org.ReadAsync(db =>
            db.Set<ShiftAssignment>().SingleAsync(a => a.EmployeeId == sam.Id, Ct)
        );
        Assert.Equal((shiftId, org.Today.AddDays(-14)), (assignment.ShiftId, assignment.StartsOn));
    }

    [Fact]
    [Trait("Req", "PPL-05")]
    public async Task The_work_email_changes_through_its_own_endpoint_and_stays_unique()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var newEmail = $"sam.{Guid.NewGuid():N}@example.test";

        using var taken = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}/work-email",
            new { workEmail = org.Admin.Email },
            Ct
        );
        using var changed = await admin.PutAsJsonAsync(
            $"{Employees}/{sam.Id}/work-email",
            new { workEmail = newEmail },
            Ct
        );

        await Problems.AssertAsync(taken, HttpStatusCode.Conflict, "common.conflict");
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        using var signedIn = await AuthedClient.ForAsync(sam with { Email = newEmail }, Ct);
    }

    [Fact]
    [Trait("Req", "DEMO-22")]
    public async Task A_demo_persons_reporting_line_and_work_email_cannot_change()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead");
        var other = await org.AddPersonAsync(Ct, "Oz Other");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.MakeDemoAsync(org.Admin.Id, lead.Id, Guid.NewGuid(), Ct);

        using var manager = await admin.PutAsJsonAsync(
            $"{Employees}/{lead.Id}",
            Body(org, lead) with
            {
                ReportingManagerId = other.Id,
            },
            Ct
        );
        using var email = await admin.PutAsJsonAsync(
            $"{Employees}/{lead.Id}/work-email",
            new { workEmail = $"lee.{Guid.NewGuid():N}@example.test" },
            Ct
        );

        await Problems.AssertAsync(manager, HttpStatusCode.Forbidden, "demo.person_protected");
        await Problems.AssertAsync(email, HttpStatusCode.Forbidden, "demo.person_protected");
    }

    private static PersonBody Body(TestOrganization org, TestPerson person) =>
        new(person.Name, org.CompanyId, org.Today);

    /// <summary>The editable fields; a test changes the ones it needs with <c>with</c>.</summary>
    private sealed record PersonBody(string Name, Guid CompanyId, DateOnly JoiningDate)
    {
        public Guid? ReportingManagerId { get; init; }
        public string JobTitle { get; init; } = "";
        public string Phone { get; init; } = "";
    }
}
