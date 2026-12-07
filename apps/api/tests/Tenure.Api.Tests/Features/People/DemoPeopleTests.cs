using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Features.People.EmployeeImports;
using Tenure.Api.Features.People.Employees;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.People.EmployeeBuilders;

namespace Tenure.Api.Tests.Features.People;

/// <summary>
/// The three demo people of a demo organization cannot be ended, suspended, demoted, given another
/// email or manager, or have the compensation permission removed, however the change is asked for
/// (09-demo.md DEMO-22, 04-security.md AUTHZ-21).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class DemoPeopleTests(TestHost host)
{
    private static readonly string[] SampleHeaders =
    [
        ImportColumns.EmployeeNumber,
        ImportColumns.FullName,
        ImportColumns.WorkEmail,
        ImportColumns.Company,
        ImportColumns.JobTitle,
        ImportColumns.JoiningDate,
        ImportColumns.Shift,
        ImportColumns.ReportingManager,
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DEMO-22")]
    public async Task The_demo_people_cannot_be_suspended_ended_or_demoted()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead", admin: true);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.MakeDemoAsync(org.Admin.Id, lead.Id, Guid.NewGuid(), Ct);

        using var suspended = await admin.PostAsync(
            $"{Employees}/{lead.Id}/suspend-access",
            null,
            Ct
        );
        using var ended = await admin.PostAsJsonAsync(
            $"{Employees}/{lead.Id}/end-employment",
            new { endDate = org.Today, reason = "other" },
            Ct
        );
        using var demoted = await admin.PutAsJsonAsync(
            $"{Employees}/{lead.Id}/account-kind",
            new { kind = "employee" },
            Ct
        );

        await Problems.AssertAsync(suspended, HttpStatusCode.Forbidden, "demo.person_protected");
        await Problems.AssertAsync(ended, HttpStatusCode.Forbidden, "demo.person_protected");
        await Problems.AssertAsync(demoted, HttpStatusCode.Forbidden, "demo.person_protected");
    }

    [Fact]
    [Trait("Req", "DEMO-22")]
    public async Task Ending_a_managers_employment_cannot_move_a_demo_person_to_another_manager()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var vp = await org.AddPersonAsync(Ct, "Val Vp", joiningDate: org.Today.AddDays(-90));
        var lead = await org.AddPersonAsync(Ct, "Lee Lead", manager: vp);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.MakeDemoAsync(org.Admin.Id, lead.Id, Guid.NewGuid(), Ct);

        using var response = await admin.PostAsJsonAsync(
            $"{Employees}/{vp.Id}/end-employment",
            new
            {
                endDate = org.Today.AddDays(5),
                reason = "resigned",
                reassignments = new[]
                {
                    new { employeeId = lead.Id, reportingManagerId = org.Admin.Id },
                },
            },
            Ct
        );

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "demo.person_protected");
        Assert.Equal(vp.Id, (await org.EmployeeAsync(lead.Id)).ReportingManagerId);
    }

    [Fact]
    [Trait("Req", "DEMO-22")]
    public async Task The_profile_turns_off_the_protected_actions_for_a_demo_person_only()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var hr = await org.AddPersonAsync(Ct, "Hal Hr", admin: true, compensation: true);
        var other = await org.AddPersonAsync(Ct, "Oda Other", admin: true, compensation: true);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.MakeDemoAsync(hr.Id, Guid.NewGuid(), Guid.NewGuid(), Ct);

        var demo = await ProfileAsync(admin, hr);
        var free = await ProfileAsync(admin, other);

        Assert.Equal((true, false), (demo.IsDemoPerson, free.IsDemoPerson));
        Assert.Equal((false, false, false, false, false, false, true), Protected(demo.Can));
        Assert.Equal((true, true, true, true, true, true, true), Protected(free.Can));
    }

    [Fact]
    [Trait("Req", "DEMO-22")]
    public async Task An_import_cannot_change_a_demo_persons_email_or_manager()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var lead = await org.AddPersonAsync(Ct, "Lee Lead");
        var number = (await org.EmployeeAsync(lead.Id)).EmployeeNumber;
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        await org.MakeDemoAsync(org.Admin.Id, lead.Id, Guid.NewGuid(), Ct);
        var emailRows = await PreviewSampleAsync(
            org,
            admin,
            [number, "", $"lee.{Guid.NewGuid():N}@example.test", "", "", "", "", ""]
        );
        var managerRows = await PreviewSampleAsync(
            org,
            admin,
            [number, "", "", "", "", "", "", org.Admin.Email]
        );

        Assert.Contains(
            new ImportIssue(ImportColumns.WorkEmail, "Not available for the demo people."),
            Assert.Single(emailRows).Errors
        );
        Assert.Contains(
            new ImportIssue(ImportColumns.ReportingManager, "Not available for the demo people."),
            Assert.Single(managerRows).Errors
        );
    }

    // A demo organization imports only the built-in sample (DEMO-43), so the test writes it.
    private static async Task<IReadOnlyList<PreviewEmployeeImport.Row>> PreviewSampleAsync(
        TestOrganization org,
        HttpClient admin,
        string[] row
    )
    {
        org.Api.Services.GetRequiredService<InMemoryFiles>().Content[ImportSource.SampleKey] =
            EmployeeImportTests.WorkbookBytes([row], SampleHeaders);
        using var form = new MultipartFormDataContent
        {
            { new StringContent(ImportSource.SampleKey), "sampleKey" },
        };
        using var response = await admin.PostAsync("/api/v1/employee-imports/preview", form, Ct);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.BodyAsync<PreviewEmployeeImport.Response>()).Rows;
    }

    private static async Task<GetEmployeeProfile.Response> ProfileAsync(
        HttpClient client,
        TestPerson person
    )
    {
        using var response = await client.GetAsync($"{Employees}/{person.Id}/profile", Ct);
        return await response.BodyAsync<GetEmployeeProfile.Response>();
    }

    private static (bool, bool, bool, bool, bool, bool, bool) Protected(
        GetEmployeeProfile.Capabilities can
    ) =>
        (
            can.EndEmployment,
            can.SuspendAccess,
            can.ChangeAccountKind,
            can.ChangeWorkEmail,
            can.ChangeReportingManager,
            can.ChangeCompensationPermission,
            can.Edit
        );
}
