using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// Adding a person (02-rules/people.md PPL-02 to PPL-06, PPL-10, PPL-20, PPL-30). Who may call
/// is proven by the permission matrix (<see cref="PeopleAccessMatrix"/>).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class CreateEmployeeTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-30")]
    public async Task Admin_adds_an_invited_person_with_the_next_number_and_a_first_shift()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = org.NewPerson(shiftId) with { JobTitle = " Analyst " };

        using var response = await admin.PostAsJsonAsync(Employees, body, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.BodyAsync<CreateEmployee.Response>();
        Assert.Equal(new LinkDelivery(LinkDeliveryKind.Email, null, null), created.Invitation);
        Assert.Single(org.Api.Mail.To(body.WorkEmail));
        var employee = await org.EmployeeAsync(created.Id);
        Assert.Equal(("Nia Newcomer", "Analyst"), (employee.Name, employee.JobTitle));
        Assert.Equal(employee.EmployeeNumber, created.EmployeeNumber);
        Assert.Null((await org.AccountAsync(created.Id)).ActivatedAt);
        var assignment = await org.ReadAsync(db =>
            db.Set<ShiftAssignment>().SingleAsync(a => a.EmployeeId == created.Id, Ct)
        );
        Assert.Equal((shiftId, org.Today), (assignment.ShiftId, assignment.StartsOn));
        Assert.Equal(
            ["employee.created", "employee.invitation-issued"],
            await org.ActionsAsync(created.Id)
        );
    }

    [Fact]
    [Trait("Req", "PPL-02")]
    public async Task An_empty_personal_email_is_no_address_and_a_malformed_one_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var empty = await admin.PostAsJsonAsync(
            Employees,
            org.NewPerson(shiftId) with
            {
                PersonalEmail = " ",
            },
            Ct
        );
        using var malformed = await admin.PostAsJsonAsync(
            Employees,
            org.NewPerson(shiftId) with
            {
                PersonalEmail = "not-an-email",
            },
            Ct
        );

        Assert.Equal(HttpStatusCode.Created, empty.StatusCode);
        var created = await empty.BodyAsync<CreateEmployee.Response>();
        Assert.Equal("", (await org.EmployeeAsync(created.Id)).PersonalEmail);
        await Problems.AssertAsync(
            malformed,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
    }

    [Fact]
    [Trait("Req", "PPL-20")]
    public async Task A_person_added_without_an_invitation_gets_no_email()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = org.NewPerson(shiftId) with { SendInvitation = false };

        using var response = await admin.PostAsJsonAsync(Employees, body, Ct);

        var created = await response.BodyAsync<CreateEmployee.Response>();
        Assert.Null(created.Invitation);
        Assert.Empty(org.Api.Mail.To(body.WorkEmail));
        Assert.Equal(["employee.created"], await org.ActionsAsync(created.Id));
    }

    [Fact]
    [Trait("Req", "PPL-05")]
    public async Task A_work_email_in_use_is_refused_whatever_its_case()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = org.NewPerson(shiftId) with
        {
            WorkEmail = $" {org.Admin.Email.ToUpperInvariant()} ",
        };

        using var response = await admin.PostAsJsonAsync(Employees, body, Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("workEmail", problem.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "PPL-30")]
    public async Task A_joining_date_more_than_365_days_ahead_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = org.NewPerson(shiftId) with { JoiningDate = org.Today.AddDays(366) };

        using var response = await admin.PostAsJsonAsync(Employees, body, Ct);

        await Problems.AssertAsync(response, HttpStatusCode.BadRequest, "common.validation_failed");
    }

    [Fact]
    [Trait("Req", "PPL-02")]
    public async Task A_date_of_birth_in_the_future_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = org.NewPerson(shiftId) with { DateOfBirth = org.Today.AddDays(1) };

        using var response = await admin.PostAsJsonAsync(Employees, body, Ct);

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("dateOfBirth", out _));
    }

    [Fact]
    [Trait("Req", "PPL-30")]
    public async Task An_unknown_shift_is_an_invalid_reference()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Employees,
            org.NewPerson(Guid.NewGuid()),
            Ct
        );

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "common.invalid_reference"
        );
    }

    [Fact]
    [Trait("Req", "ORG-32")]
    public async Task A_manager_whose_employment_ended_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        var former = await org.AddPersonAsync(
            Ct,
            "Fay Former",
            joiningDate: org.Today.AddDays(-30)
        );
        await Tenure.Api.Tests.Features.Organization.DepartmentBuilders.EndEmploymentAsync(
            org,
            former,
            org.Today.AddDays(-1),
            Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var body = org.NewPerson(shiftId) with { ReportingManagerId = former.Id };

        using var response = await admin.PostAsJsonAsync(Employees, body, Ct);

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "people.manager_ended"
        );
    }

    [Fact]
    [Trait("Req", "DEMO-55")]
    public async Task A_demo_organization_holds_at_most_100_people()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var shiftId = await org.AddShiftAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.WriteAsync(
            (_, db) =>
            {
                // 99 more people make 100 with the Admin.
                for (var i = 0; i < 99; i++)
                {
                    db.Add(
                        new Tenure.Api.Features.People.Domain.Employee(
                            Guid.CreateVersion7(),
                            $"F-{i}",
                            $"Filler {i}",
                            org.CompanyId,
                            org.Today
                        )
                    );
                }

                return Task.CompletedTask;
            },
            Ct
        );
        await org.MakeDemoAsync(org.Admin.Id, Guid.NewGuid(), Guid.NewGuid(), Ct);

        using var response = await admin.PostAsJsonAsync(Employees, org.NewPerson(shiftId), Ct);

        await Problems.AssertAsync(
            response,
            HttpStatusCode.UnprocessableEntity,
            "demo.people_limit"
        );
    }
}
