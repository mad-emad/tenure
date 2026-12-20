using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// Ending employment, clearing the end date and reactivating (02-rules/people.md PPL-44, PPL-47,
/// PPL-49, PPL-80, PPL-81, PPL-84, PPL-85).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class EndEmploymentTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-81")]
    public async Task Ending_employment_records_the_end_and_moves_the_direct_reports()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead", joiningDate: org.Today.AddDays(-90));
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: lead);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{lead.Id}/end-employment",
            new
            {
                endDate = org.Today.AddDays(5),
                reason = "resigned",
                note = "Moving abroad.",
                reassignments = new[]
                {
                    new { employeeId = report.Id, reportingManagerId = (Guid?)org.Admin.Id },
                },
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var ended = await org.EmployeeAsync(lead.Id);
        Assert.Equal(
            (org.Today.AddDays(5), EmploymentEndReason.Resigned),
            (ended.EndDate, ended.EndReason)
        );
        Assert.Equal(org.Admin.Id, (await org.EmployeeAsync(report.Id)).ReportingManagerId);
        Assert.Equal(["employee.employment-ended"], await org.ActionsAsync(lead.Id));
        Assert.Equal(["employee.updated"], await org.ActionsAsync(report.Id));
    }

    [Fact]
    [Trait("Req", "AUTHZ-14")]
    public async Task An_admin_cannot_end_their_own_employment()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{org.Admin.Id}/end-employment",
            new { endDate = org.Today, reason = "other" },
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "people.self_change");
    }

    [Theory]
    [Trait("Req", "PPL-80")]
    [InlineData(-1)]
    [InlineData(366)]
    public async Task An_end_date_before_joining_or_over_a_year_ahead_is_refused(int offset)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{sam.Id}/end-employment",
            new { endDate = org.Today.AddDays(offset), reason = "terminated" },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("endDate", out _));
    }

    [Fact]
    [Trait("Req", "PPL-80")]
    public async Task An_end_date_before_a_check_in_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddDays(-30));
        await org.AddAttendanceDayAsync(sam, org.Today.AddDays(-2), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{sam.Id}/end-employment",
            new { endDate = org.Today.AddDays(-5), reason = "other" },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "people.records_after_end_date"
        );
    }

    [Fact]
    [Trait("Req", "PPL-49")]
    public async Task No_change_may_leave_the_organization_without_an_admin_who_can_act()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        // Ada's recorded end date means she no longer counts as an Admin who can act, so Bo is
        // the last one, and the last holder of the compensation permission.
        await Tenure.Api.Tests.Features.Organization.DepartmentBuilders.EndEmploymentAsync(
            org,
            org.Admin,
            org.Today.AddDays(30),
            Ct
        );
        var bo = await org.AddPersonAsync(Ct, "Bo Second", admin: true, compensation: true);
        using var ada = await AuthedClient.ForAsync(org.Admin, Ct);

        using var ended = await ada.PostAsJsonAsync(
            $"{Employees}/{bo.Id}/end-employment",
            new { endDate = org.Today, reason = "other" },
            Ct
        );
        using var suspended = await ada.PostAsync($"{Employees}/{bo.Id}/suspend-access", null, Ct);
        using var demoted = await ada.PutAsJsonAsync(
            $"{Employees}/{bo.Id}/account-kind",
            new { kind = "employee" },
            Ct
        );
        using var revoked = await ada.PutAsJsonAsync(
            $"{Employees}/{bo.Id}/compensation-permission",
            new { holds = false },
            Ct
        );

        await Problems.AssertAsync(ended, HttpStatusCode.Conflict, "people.last_admin");
        await Problems.AssertAsync(suspended, HttpStatusCode.Conflict, "people.last_admin");
        await Problems.AssertAsync(demoted, HttpStatusCode.Conflict, "people.last_admin");
        await Problems.AssertAsync(
            revoked,
            HttpStatusCode.Conflict,
            "people.last_compensation_holder"
        );
    }

    [Fact]
    [Trait("Req", "PPL-84")]
    public async Task A_future_end_date_can_be_cleared()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var ended = await admin.PostAsJsonAsync(
            $"{Employees}/{sam.Id}/end-employment",
            new { endDate = org.Today.AddDays(10), reason = "resigned" },
            Ct
        );

        using var cleared = await admin.PostAsync($"{Employees}/{sam.Id}/clear-end-date", null, Ct);
        using var again = await admin.PostAsync($"{Employees}/{sam.Id}/clear-end-date", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, ended.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, cleared.StatusCode);
        Assert.Null((await org.EmployeeAsync(sam.Id)).EndDate);
        await Problems.AssertAsync(again, HttpStatusCode.Conflict, "common.state_changed");
    }

    [Fact]
    [Trait("Req", "PPL-85")]
    public async Task An_ended_person_is_reactivated_with_a_new_joining_date_and_shift()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        var sam = await org.AddPersonAsync(Ct, joiningDate: org.Today.AddDays(-400));
        await Tenure.Api.Tests.Features.Organization.DepartmentBuilders.EndEmploymentAsync(
            org,
            sam,
            org.Today.AddDays(-100),
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var tooEarly = await admin.PostAsJsonAsync(
            $"{Employees}/{sam.Id}/reactivate",
            new
            {
                joiningDate = org.Today.AddDays(-100),
                shiftId,
                companyId = org.CompanyId,
            },
            Ct
        );
        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{sam.Id}/reactivate",
            new
            {
                joiningDate = org.Today,
                shiftId,
                companyId = org.CompanyId,
                jobTitle = "Returning analyst",
            },
            Ct
        );

        await Problems.AssertAsync(tooEarly, HttpStatusCode.BadRequest, "common.validation_failed");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.BodyAsync<ReactivateEmployee.Response>();
        Assert.Equal(new ReactivateEmployee.Response(LifecycleState.Active, null), body);
        var employee = await org.EmployeeAsync(sam.Id);
        Assert.Equal(
            (org.Today, (DateOnly?)null, "Returning analyst"),
            (employee.JoiningDate, employee.EndDate, employee.JobTitle)
        );
        Assert.True(
            await org.ReadAsync(db =>
                db.Set<ShiftAssignment>()
                    .AnyAsync(a => a.EmployeeId == sam.Id && a.StartsOn == org.Today, Ct)
            )
        );
        Assert.Contains(
            "employee.reactivated",
            await org.ActionsAsync(sam.Id),
            StringComparer.Ordinal
        );
    }

    [Fact]
    [Trait("Req", "PPL-47")]
    public async Task Only_an_ended_person_can_be_reactivated()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{sam.Id}/reactivate",
            new
            {
                joiningDate = org.Today,
                shiftId,
                companyId = org.CompanyId,
            },
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.Conflict, "common.state_changed");
    }

    [Fact]
    [Trait("Req", "ORG-31")]
    public async Task Two_reports_moved_onto_each_other_are_refused_as_a_loop()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead", joiningDate: org.Today.AddDays(-90));
        var first = await org.AddPersonAsync(Ct, "Rae Report", manager: lead);
        var second = await org.AddPersonAsync(Ct, "Ray Report", manager: lead);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{lead.Id}/end-employment",
            new
            {
                endDate = org.Today.AddDays(5),
                reason = "resigned",
                reassignments = new[]
                {
                    new { employeeId = first.Id, reportingManagerId = (Guid?)second.Id },
                    new { employeeId = second.Id, reportingManagerId = (Guid?)first.Id },
                },
            },
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "people.hierarchy_cycle"
        );
        Assert.Equal(lead.Id, (await org.EmployeeAsync(first.Id)).ReportingManagerId);
        Assert.Null((await org.EmployeeAsync(lead.Id)).EndDate);
    }

    [Fact]
    [Trait("Req", "PPL-81")]
    public async Task A_direct_report_listed_twice_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead", joiningDate: org.Today.AddDays(-90));
        var report = await org.AddPersonAsync(Ct, "Rae Report", manager: lead);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{lead.Id}/end-employment",
            new
            {
                endDate = org.Today.AddDays(5),
                reason = "resigned",
                reassignments = new[]
                {
                    new { employeeId = report.Id, reportingManagerId = (Guid?)org.Admin.Id },
                    new { employeeId = report.Id, reportingManagerId = (Guid?)null },
                },
            },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(
            problem.GetProperty("errors").TryGetProperty("reassignments[1].employeeId", out _)
        );
        Assert.Null((await org.EmployeeAsync(lead.Id)).EndDate);
    }
}
