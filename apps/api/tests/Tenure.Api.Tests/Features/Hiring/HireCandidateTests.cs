using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class HireCandidateTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HIRE-40")]
    [Trait("Req", "HIRE-42")]
    [Trait("Req", "HIRE-05")]
    [Trait("Req", "HIRE-45")]
    public async Task Plain_admin_hiring_copies_offer_pay_creates_employee_and_refuses_a_second_hire()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var plainAdminPerson = await org.AddPersonAsync(Ct, "Casey Admin", admin: true);
        var manager = await org.AddPersonAsync(Ct, "Morgan Lead");
        using var compAdmin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var plainAdmin = await AuthedClient.ForAsync(plainAdminPerson, Ct);

        var candidate = await HiringTestData.CreateCandidateAsync(
            compAdmin,
            Ct,
            "Hana Kobayashi",
            "hana.hire@example.com",
            "Account Executive"
        );
        var offer = await HiringTestData.CreateOfferAsync(
            compAdmin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(12),
            org.Today.AddDays(2),
            Ct,
            jobTitle: "Account Executive"
        );
        await HiringTestData.SetPayAsync(compAdmin, offer.Id, 6300m, PaymentMethod.Cheque, Ct);
        await HiringTestData.ReleaseAndAcceptAsync(compAdmin, offer.Id, Ct);

        var shiftId = await org.DefaultShiftIdAsync(Ct);
        var input = HiringTestData.HireInput(
            shiftId,
            candidate,
            offer,
            reportingManagerId: manager.Id
        );
        using var hireResp = await plainAdmin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/hire",
            input,
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, hireResp.StatusCode);
        var hired = (
            await hireResp.Content.ReadFromJsonAsync<HireCandidate.Response>(
                HiringTestData.Json,
                Ct
            )
        )!;

        Assert.NotNull(hired.Invitation);
        await AssertHiredCandidateIsReadOnlyAsync(plainAdmin, candidate.Id, input);
        await AssertHiredRecordAsync(org, candidate.Id, manager.Id, hired);
    }

    [Fact]
    [Trait("Req", "HIRE-40")]
    [Trait("Req", "HIRE-43")]
    public async Task Hire_refuses_a_taken_email_and_an_unaccepted_offer()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var shiftId = await org.DefaultShiftIdAsync(Ct);

        var draftCandidate = await HiringTestData.CreateCandidateAsync(
            admin,
            Ct,
            "Draft Person",
            "draft@example.com"
        );
        var draftOffer = await HiringTestData.CreateOfferAsync(
            admin,
            draftCandidate.Id,
            org.CompanyId,
            org.Today.AddDays(10),
            org.Today.AddDays(5),
            Ct
        );
        using var draftHire = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{draftCandidate.Id}/hire",
            HiringTestData.HireInput(shiftId, draftCandidate, draftOffer),
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, draftHire.StatusCode);

        await HiringTestData.ReleaseAndAcceptAsync(admin, draftOffer.Id, Ct);
        using var conflictHire = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{draftCandidate.Id}/hire",
            HiringTestData.HireInput(shiftId, draftCandidate, draftOffer, email: org.Admin.Email),
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, conflictHire.StatusCode);

        var hiredEmployeeId = await org.ReadAsync(db =>
            db.Set<Candidate>()
                .Where(c => c.Id == draftCandidate.Id)
                .Select(c => c.HiredEmployeeId)
                .SingleAsync(Ct)
        );
        Assert.Null(hiredEmployeeId);
    }

    [Fact]
    [Trait("Req", "HIRE-42")]
    [Trait("Req", "PPL-02")]
    public async Task Hire_applies_the_phone_rules_of_adding_a_person()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var offer = await HiringTestData.CreateOfferAsync(
            admin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(12),
            org.Today.AddDays(2),
            Ct
        );
        await HiringTestData.ReleaseAndAcceptAsync(admin, offer.Id, Ct);
        var input = HiringTestData.HireInput(await org.DefaultShiftIdAsync(Ct), candidate, offer);

        using var refused = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/hire",
            input with
            {
                Phone = "abc",
                EmergencyContactPhone = "call me",
                PersonalEmail = "not an email",
            },
            Ct
        );
        var problem = await Problems.AssertAsync(
            refused,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("phone", out _));
        Assert.True(errors.TryGetProperty("emergencyContactPhone", out _));
        Assert.True(errors.TryGetProperty("personalEmail", out _));

        // A blank personal email is "none", as on "Add person".
        using var hired = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidate.Id}/hire",
            input with
            {
                PersonalEmail = "  ",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, hired.StatusCode);
    }

    private static async Task AssertHiredCandidateIsReadOnlyAsync(
        HttpClient plainAdmin,
        Guid candidateId,
        HireCandidate.Request input
    )
    {
        using var repeat = await plainAdmin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/hire",
            input with
            {
                WorkEmail = "hana.second@example.com",
            },
            Ct
        );
        var problem = await Problems.AssertAsync(
            repeat,
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        Assert.Equal("hired", problem.GetProperty("currentStatus").GetString());

        using var deleteAttempt = await plainAdmin.DeleteAsync(
            $"/api/v1/candidates/{candidateId}",
            Ct
        );
        Assert.Equal(HttpStatusCode.Conflict, deleteAttempt.StatusCode);
    }

    private static async Task AssertHiredRecordAsync(
        TestOrganization org,
        Guid candidateId,
        Guid managerId,
        HireCandidate.Response hired
    )
    {
        var result = await org.ReadAsync(async db =>
        {
            var employee = await db.Set<Employee>().SingleAsync(e => e.Id == hired.EmployeeId, Ct);
            var pay = await db.Set<PayStructure>()
                .SingleAsync(p => p.EmployeeId == hired.EmployeeId, Ct);
            var audit = await db.Set<AuditEvent>()
                .SingleAsync(e => e.EntityId == candidateId && e.Action == "candidate.hired", Ct);
            return (employee, pay, audit);
        });
        Assert.Equal("Hana Kobayashi", result.employee.Name);
        Assert.Equal(managerId, result.employee.ReportingManagerId);
        Assert.Equal(6300m, result.pay.BasicSalary);
        Assert.Equal(PaymentMethod.Cheque, result.pay.PaymentMethod);
        Assert.Contains(hired.EmployeeNumber, result.audit.Note, StringComparison.Ordinal);
    }
}
