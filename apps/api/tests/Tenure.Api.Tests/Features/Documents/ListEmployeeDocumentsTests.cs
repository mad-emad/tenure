using System.Text.Json;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Documents.DocumentBuilders;

namespace Tenure.Api.Tests.Features.Documents;

/// <summary>The Admin document view's tabs (02-rules/documents.md DOC-31 to DOC-33).</summary>
[Trait("Kind", "Integration")]
public sealed class ListEmployeeDocumentsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Story(
        Guid TypeId,
        Guid SamExpired,
        Guid LeeOld,
        Guid LeeNew,
        Guid KimRejected,
        Guid IvyWaiting
    );

    [Fact]
    [Trait("Req", "DOC-31")]
    [Trait("Req", "DOC-32")]
    [Trait("Req", "DOC-33")]
    public async Task Tabs_follow_each_persons_current_document_and_leave_out_ended_people()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var story = await TellAsync(org);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        async Task<List<(string Name, Guid? Document)>> TabAsync(string tab)
        {
            var page = await (
                await admin.GetAsync(
                    $"{EmployeeDocuments}?tab={tab}&documentTypeId={story.TypeId}",
                    Ct
                )
            ).BodyAsync();
            return
            [
                .. page.GetProperty("items")
                    .EnumerateArray()
                    .Select(item =>
                        (
                            item.GetProperty("employeeName").GetString()!,
                            item.GetProperty("documentId").ValueKind == JsonValueKind.Null
                                ? (Guid?)null
                                : item.GetProperty("documentId").GetGuid()
                        )
                    ),
            ];
        }

        // Lee's renewal supersedes the expired passport; Max has left.
        Assert.Equal([("Sam Expired", story.SamExpired)], await TabAsync("expired"));
        Assert.Equal([("Lee Renewed", story.LeeNew)], await TabAsync("expiring"));
        Assert.Equal(
            ["Ada Admin", "Kim Rejected", "Sam Expired"],
            (await TabAsync("required")).Select(row => row.Name),
            StringComparer.Ordinal
        );
        Assert.Equal([("Kim Rejected", story.KimRejected)], await TabAsync("rejected"));
        Assert.Equal([("Ivy Waiting", story.IvyWaiting)], await TabAsync("waiting"));
        // The Verified tab lists every verified upload, superseded ones included.
        Assert.Contains(await TabAsync("verified"), row => row.Document == story.LeeOld);
    }

    [Fact]
    [Trait("Req", "API-58")]
    public async Task The_required_tab_refuses_a_sort_its_rows_cannot_have()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var byType = await admin.GetAsync(
            $"{EmployeeDocuments}?tab=required&sort=typeName",
            Ct
        );
        using var byUpload = await admin.GetAsync(
            $"{EmployeeDocuments}?tab=required&sort=-createdAt",
            Ct
        );

        Assert.Equal(System.Net.HttpStatusCode.OK, byType.StatusCode);
        await Problems.AssertAsync(
            byUpload,
            System.Net.HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
    }

    // One mandatory Passport type with an expiry, and one person per case of DOC-31 to DOC-33.
    private static async Task<Story> TellAsync(TestOrganization org)
    {
        var today = org.Today;
        var joined = today.AddYears(-1);
        var sam = await org.AddPersonAsync(Ct, "Sam Expired", joiningDate: joined);
        var lee = await org.AddPersonAsync(Ct, "Lee Renewed", joiningDate: joined);
        var kim = await org.AddPersonAsync(Ct, "Kim Rejected", joiningDate: joined);
        var max = await org.AddPersonAsync(Ct, "Max Ended", joiningDate: joined);
        var ivy = await org.AddPersonAsync(Ct, "Ivy Waiting", joiningDate: joined);
        var type = await org.AddDocumentTypeAsync("Passport", mandatory: true, hasExpiry: true);
        await org.WriteAsync(
            async (_, db) =>
                (await db.Set<Employee>().FindAsync([max.Id], Ct))!.EndEmployment(
                    today.AddDays(-1),
                    EmploymentEndReason.Other
                ),
            Ct
        );

        var samExpired = await org.AddDocumentAsync(sam, type, 20, expiresOn: today.AddDays(-1));
        var leeOld = await org.AddDocumentAsync(lee, type, 20, expiresOn: today.AddDays(-3));
        var leeNew = await org.AddDocumentAsync(lee, type, 2, expiresOn: today.AddDays(30));
        await org.AddDocumentAsync(kim, type, 20, expiresOn: today.AddDays(90));
        var kimRejected = await org.AddDocumentAsync(
            kim,
            type,
            1,
            EmployeeDocumentStatus.Rejected,
            today.AddDays(5)
        );
        await org.AddDocumentAsync(max, type, 20, expiresOn: today.AddDays(-2));
        await org.AddDocumentAsync(max, type, 10, expiresOn: today.AddDays(3));
        var ivyWaiting = await org.AddDocumentAsync(
            ivy,
            type,
            1,
            EmployeeDocumentStatus.Waiting,
            today.AddDays(31)
        );
        return new Story(type.Id, samExpired, leeOld, leeNew, kimRejected, ivyWaiting);
    }
}
