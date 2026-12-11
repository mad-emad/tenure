using System.Net;
using System.Net.Http.Headers;
using Tenure.Api.Features.Exits.Requests;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Exits;

[Trait("Kind", "Integration")]
public sealed class ExitAttachmentsAndAccessTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "EXIT-03")]
    [Trait("Req", "EXIT-05")]
    [Trait("Req", "EXIT-30")]
    [Trait("Req", "EXIT-31")]
    [Trait("Req", "TEST-29")]
    public async Task Resignation_attachments_are_capped_at_five_and_follow_exit_read_rules()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Manager Lead");
        var staff = await org.AddPersonAsync(Ct, "Direct Report", manager: manager);
        using var employee = await AuthedClient.ForAsync(staff, Ct);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var exit = await ExitsTestData.FileResignationAsync(employee, org.Today.AddDays(14), Ct);
        var endpoint = $"/api/v1/exits/{exit.Id}/attachments";

        ExitAttachmentResponse? first = null;
        for (var i = 1; i <= 5; i++)
        {
            using var upload = await UploadPdfAsync(employee, endpoint, $"letter-{i}.pdf");
            Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
            first ??= await upload.Content.ReadFromJsonAsync<ExitAttachmentResponse>(
                ExitsTestData.Json,
                Ct
            );
        }

        // 6th file is refused (EXIT-03 max 5).
        using var sixth = await UploadPdfAsync(employee, endpoint, "letter-6.pdf");
        Assert.Equal(HttpStatusCode.BadRequest, sixth.StatusCode);

        // Self and Admin download; manager cannot view exit or download its files (EXIT-31).
        using var ownerOk = await employee.GetAsync(first!.Url, Ct);
        Assert.Equal(HttpStatusCode.OK, ownerOk.StatusCode);
        using var adminOk = await admin.GetAsync(first.Url, Ct);
        Assert.Equal(HttpStatusCode.OK, adminOk.StatusCode);
        using var managerDeniedFile = await lead.GetAsync(first.Url, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, managerDeniedFile.StatusCode);
        using var managerDeniedDetail = await lead.GetAsync($"/api/v1/exits/{exit.Id}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, managerDeniedDetail.StatusCode);

        // Admin cannot remove another filer's attachment (403); filer removes it cleanly.
        using var adminDel = await admin.DeleteAsync($"{endpoint}/{first.Id}", Ct);
        Assert.Equal(HttpStatusCode.Forbidden, adminDel.StatusCode);
        using var ownerDel = await employee.DeleteAsync($"{endpoint}/{first.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, ownerDel.StatusCode);
    }

    [Fact]
    [Trait("Req", "EXIT-30")]
    public async Task Termination_attachment_is_forbidden_to_the_leaving_employee()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var secondAdmin = await org.AddPersonAsync(Ct, "Second Admin", admin: true);
        var staff = await org.AddPersonAsync(Ct, "Leaving Staff");
        using var proposer = await AuthedClient.ForAsync(org.Admin, Ct);
        using var reviewer = await AuthedClient.ForAsync(secondAdmin, Ct);
        using var target = await AuthedClient.ForAsync(staff, Ct);

        var term = await ExitsTestData.FileTerminationAsync(
            proposer,
            staff.Id,
            org.Today.AddDays(10),
            Ct
        );
        using var upload = await UploadPdfAsync(
            proposer,
            $"/api/v1/exits/{term.Id}/attachments",
            "termination-memo.pdf"
        );
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var attachment = (
            await upload.Content.ReadFromJsonAsync<ExitAttachmentResponse>(ExitsTestData.Json, Ct)
        )!;

        using var targetDenied = await target.GetAsync(attachment.Url, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, targetDenied.StatusCode);
        using var otherAdminOk = await reviewer.GetAsync(attachment.Url, Ct);
        Assert.Equal(HttpStatusCode.OK, otherAdminOk.StatusCode);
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
