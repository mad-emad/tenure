using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Offers;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Integration")]
public sealed class JobOfferPayAndDocumentsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "HIRE-21")]
    [Trait("Req", "AUTHZ-34")]
    [Trait("Req", "ACT-05")]
    public async Task Pay_endpoint_is_restricted_isolated_from_offer_edits_and_redacted_in_audit()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var plainAdminPerson = await org.AddPersonAsync(Ct, "Alex Admin", admin: true);
        using var compAdmin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var plainAdmin = await AuthedClient.ForAsync(plainAdminPerson, Ct);

        var candidate = await HiringTestData.CreateCandidateAsync(compAdmin, Ct);
        var offer = await HiringTestData.CreateOfferAsync(
            compAdmin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(10),
            org.Today.AddDays(5),
            Ct
        );

        await AssertPlainAdminDeniedPayAsync(plainAdmin, offer.Id);
        await HiringTestData.SetPayAsync(compAdmin, offer.Id, 8250.50m, PaymentMethod.Cash, Ct);
        await AssertOfferResponseOmitsPayAsync(compAdmin, offer.Id);

        using var edited = await plainAdmin.PutAsJsonAsync(
            $"/api/v1/job-offers/{offer.Id}",
            new JobOfferInput
            {
                JobTitle = "Staff Engineer",
                CompanyId = org.CompanyId,
                JoiningDate = org.Today.AddDays(12),
                ValidUntil = org.Today.AddDays(5),
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);

        using var payResp = await compAdmin.GetAsync($"/api/v1/job-offers/{offer.Id}/pay", Ct);
        Assert.Equal(HttpStatusCode.OK, payResp.StatusCode);
        var pay = await payResp.Content.ReadFromJsonAsync<JobOfferPayResponse>(
            HiringTestData.Json,
            Ct
        );
        Assert.Equal(8250.50m, pay!.BasicSalary);
        Assert.Equal(PaymentMethod.Cash, pay.PaymentMethod);

        var auditChanges = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == offer.Id && e.Action == "job-offer.updated")
                .Select(e => e.Changes)
                .ToListAsync(Ct)
        );
        // The two edits share an instant on the test clock. Inspect both regardless of row order.
        Assert.Equal(2, auditChanges.Count);
        Assert.Single(auditChanges, changes =>
            changes?.Contains("basicSalary", StringComparison.Ordinal) == true
        );
        Assert.Single(auditChanges, changes =>
            changes?.Contains("paymentMethod", StringComparison.Ordinal) == true
        );
        Assert.All(auditChanges, changes =>
            Assert.DoesNotContain("8250", changes ?? "", StringComparison.Ordinal)
        );
    }

    [Fact]
    [Trait("Req", "HIRE-20")]
    [Trait("Req", "HIRE-27")]
    public async Task Offer_documents_are_admin_only_capped_at_five_and_draft_only()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var employee = await AuthedClient.ForAsync(staff, Ct);

        var candidate = await HiringTestData.CreateCandidateAsync(admin, Ct);
        var offer = await HiringTestData.CreateOfferAsync(
            admin,
            candidate.Id,
            org.CompanyId,
            org.Today.AddDays(10),
            org.Today.AddDays(5),
            Ct
        );
        var endpoint = $"/api/v1/job-offers/{offer.Id}/documents";

        JobOfferDocumentResponse? first = null;
        for (var i = 1; i <= 5; i++)
        {
            using var upload = await UploadPdfAsync(admin, endpoint, $"contract-{i}.pdf");
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            first ??= await upload.Content.ReadFromJsonAsync<JobOfferDocumentResponse>(
                HiringTestData.Json,
                Ct
            );
        }

        using var sixth = await UploadPdfAsync(admin, endpoint, "contract-6.pdf");
        Assert.Equal(HttpStatusCode.BadRequest, sixth.StatusCode);

        using var okDownload = await admin.GetAsync(first!.Url, Ct);
        Assert.Equal(HttpStatusCode.OK, okDownload.StatusCode);
        using var deniedDownload = await employee.GetAsync(first.Url, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, deniedDownload.StatusCode);

        using var removed = await admin.DeleteAsync($"{endpoint}/{first.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        using var released = await admin.PostAsync(
            $"/api/v1/job-offers/{offer.Id}/release",
            null,
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, released.StatusCode);

        using var afterRelease = await UploadPdfAsync(admin, endpoint, "late.pdf");
        Assert.Equal(HttpStatusCode.Conflict, afterRelease.StatusCode);
    }

    private static async Task AssertPlainAdminDeniedPayAsync(HttpClient plainAdmin, Guid offerId)
    {
        using var getDenied = await plainAdmin.GetAsync($"/api/v1/job-offers/{offerId}/pay", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, getDenied.StatusCode);
        using var putDenied = await plainAdmin.PutAsJsonAsync(
            $"/api/v1/job-offers/{offerId}/pay",
            new UpdateJobOfferPay.Request
            {
                BasicSalary = 8200m,
                PaymentMethod = PaymentMethod.BankTransfer,
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Forbidden, putDenied.StatusCode);
    }

    private static async Task AssertOfferResponseOmitsPayAsync(HttpClient compAdmin, Guid offerId)
    {
        using var resp = await compAdmin.GetAsync($"/api/v1/job-offers/{offerId}", Ct);
        var raw = await resp.Content.ReadAsStringAsync(Ct);
        Assert.DoesNotContain("basicSalary", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("paymentMethod", raw, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("8250", raw, StringComparison.Ordinal);
    }

    private static Task<HttpResponseMessage> UploadPdfAsync(
        HttpClient client,
        string endpoint,
        string fileName
    )
    {
        var bytes = new ByteArrayContent("%PDF-1.7\nSAMPLE"u8.ToArray());
        bytes.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var form = new MultipartFormDataContent { { bytes, "file", fileName } };
        return client.PostAsync(endpoint, form, Ct);
    }
}
