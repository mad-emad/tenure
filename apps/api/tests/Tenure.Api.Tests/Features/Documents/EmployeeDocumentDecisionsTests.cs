using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Documents;
using Tenure.Api.Features.Documents.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;
using static Tenure.Api.Tests.Features.Documents.DocumentBuilders;

namespace Tenure.Api.Tests.Features.Documents;

/// <summary>
/// Verification, notifications and deletion of employee documents (02-rules/documents.md DOC-20
/// to DOC-25; cross-cutting.md X-41, X-43, X-47; notifications.md NTF-08).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class EmployeeDocumentDecisionsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DOC-20")]
    [Trait("Req", "X-42")]
    public async Task An_admin_cannot_decide_their_own_document()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        var type = await org.AddDocumentTypeAsync();
        using var self = await AuthedClient.ForAsync(bo, Ct);
        var doc = await (await self.UploadAsync(type.Id)).BodyAsync(HttpStatusCode.Created);
        var url = $"{EmployeeDocuments}/{doc.GetProperty("id").GetGuid()}";

        Assert.Equal("waiting", doc.GetProperty("status").GetString());
        Assert.False(doc.GetProperty("canDecide").GetBoolean());
        await Problems.AssertAsync(
            await self.PostAsync(url + "/verify", null, Ct),
            HttpStatusCode.Forbidden,
            "documents.own_request"
        );
        await Problems.AssertAsync(
            await self.PostAsJsonAsync(url + "/reject", new { reason = "Mine" }, Ct),
            HttpStatusCode.Forbidden,
            "documents.own_request"
        );
    }

    [Fact]
    [Trait("Req", "X-47")]
    [Trait("Req", "NTF-08")]
    public async Task A_sole_admins_own_upload_is_verified_automatically_and_notifies_nobody()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var type = await org.AddDocumentTypeAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var doc = await (await admin.UploadAsync(type.Id)).BodyAsync(HttpStatusCode.Created);

        Assert.Equal("verified", doc.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, doc.GetProperty("decidedBy").ValueKind);
        await AssertAutomaticallyVerifiedAsync(org, doc.GetProperty("id").GetGuid());
    }

    [Fact]
    [Trait("Req", "X-47")]
    [Trait("Req", "NTF-08")]
    public async Task A_waiting_document_left_without_a_decider_is_verified_without_a_notification()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        var type = await org.AddDocumentTypeAsync();
        using var self = await AuthedClient.ForAsync(bo, Ct);
        var doc = await (await self.UploadAsync(type.Id)).BodyAsync(HttpStatusCode.Created);
        var id = doc.GetProperty("id").GetGuid();
        Assert.Equal("waiting", doc.GetProperty("status").GetString());

        // Ada, the only other Admin, loses access; the daily run, which has no actor, then finds
        // Bo's document without an eligible decider. It runs twice to show it is idempotent.
        await org.WriteAsync(
            async (_, db) =>
                (await db.Set<Account>().SingleAsync(a => a.Id == org.Admin.Id, Ct)).SuspendAccess(
                    org.Api.Clock.GetUtcNow()
                ),
            Ct
        );
        await using (var scope = org.Api.Services.CreateAsyncScope())
        {
            using var entered = scope
                .ServiceProvider.GetRequiredService<TenantContext>()
                .Enter(org.Id);
            var task = scope
                .ServiceProvider.GetServices<IDailyTask>()
                .OfType<DocumentsDailyTask>()
                .Single();
            await task.RunAsync(org.Id, org.Today, Ct);
            await task.RunAsync(org.Id, org.Today, Ct);
        }

        var after = await (await self.GetAsync($"{EmployeeDocuments}/{id}", Ct)).BodyAsync();
        Assert.Equal("verified", after.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, after.GetProperty("decidedBy").ValueKind);
        await AssertAutomaticallyVerifiedAsync(org, id, submittedTo: org.Admin.Id);
    }

    [Fact]
    [Trait("Req", "DOC-24")]
    public async Task A_waiting_upload_notifies_every_other_admin_and_a_decision_notifies_the_owner()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var type = await org.AddDocumentTypeAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var boClient = await AuthedClient.ForAsync(bo, Ct);
        using var samClient = await AuthedClient.ForAsync(sam, Ct);

        var samDoc = (
            await (await samClient.UploadAsync(type.Id)).BodyAsync(HttpStatusCode.Created)
        )
            .GetProperty("id")
            .GetGuid();
        var boDoc = (await (await boClient.UploadAsync(type.Id)).BodyAsync(HttpStatusCode.Created))
            .GetProperty("id")
            .GetGuid();
        var verified = await (
            await admin.PostAsync($"{EmployeeDocuments}/{samDoc}/verify", null, Ct)
        ).BodyAsync();
        Assert.Equal("Ada Admin", verified.GetProperty("decidedBy").GetString());

        Assert.Equal(
            new[]
            {
                (org.Admin.Id, NotificationKind.DocumentSubmitted),
                (bo.Id, NotificationKind.DocumentSubmitted),
                (sam.Id, NotificationKind.DocumentDecided),
            }.Order(),
            (await NotificationsAsync(org, samDoc)).Order()
        );
        Assert.Equal(
            [(org.Admin.Id, NotificationKind.DocumentSubmitted)],
            await NotificationsAsync(org, boDoc)
        );
    }

    [Fact]
    [Trait("Req", "DOC-25")]
    [Trait("Req", "X-41")]
    [Trait("Req", "X-43")]
    public async Task The_owner_withdraws_waiting_and_deletes_rejected_but_not_verified_documents()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        var lee = await org.AddPersonAsync(Ct, "Lee Other");
        var type = await org.AddDocumentTypeAsync();
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var self = await AuthedClient.ForAsync(sam, Ct);
        using var other = await AuthedClient.ForAsync(lee, Ct);
        async Task<string> UploadAsync() =>
            $"{EmployeeDocuments}/{(await (await self.UploadAsync(type.Id)).BodyAsync(HttpStatusCode.Created)).GetProperty("id").GetGuid()}";

        // An Admin verifies first; the owner's withdraw then finds it decided (X-43).
        var verified = await UploadAsync();
        using (var verify = await admin.PostAsync(verified + "/verify", null, Ct))
            Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        var stale = await Problems.AssertAsync(
            await self.DeleteAsync(verified, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
        Assert.Equal("verified", stale.GetProperty("currentStatus").GetString());
        await Problems.AssertAsync(
            await other.DeleteAsync(verified, Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );

        var waiting = await UploadAsync();
        using (var withdrawn = await self.DeleteAsync(waiting, Ct))
            Assert.Equal(HttpStatusCode.NoContent, withdrawn.StatusCode);

        var rejected = await UploadAsync();
        using (
            var reject = await admin.PostAsJsonAsync(
                rejected + "/reject",
                new { reason = "Blurred" },
                Ct
            )
        )
            Assert.Equal(HttpStatusCode.OK, reject.StatusCode);
        using (var deleted = await self.DeleteAsync(rejected, Ct))
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        using var byAdmin = await admin.DeleteAsync(verified, Ct);
        Assert.Equal(HttpStatusCode.NoContent, byAdmin.StatusCode);
        var actions = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e =>
                    e.EntityType == nameof(EmployeeDocument) && e.Action.EndsWith(".deleted")
                )
                .CountAsync(Ct)
        );
        Assert.Equal(3, actions);
    }

    [Fact]
    [Trait("Req", "X-71")]
    [Trait("Req", "X-80")]
    public async Task A_mandatory_value_of_only_spaces_is_refused_on_its_field()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var type = await org.AddDocumentTypeAsync(
            "Passport",
            requiresVerification: false,
            fields:
            [
                ("Issuer", CustomFieldType.Text, false),
                ("Number", CustomFieldType.Text, true),
            ]
        );
        var fields = await org.ReadAsync(db =>
            db.Set<DocumentTypeField>()
                .Where(f => f.DocumentTypeId == type.Id)
                .OrderBy(f => f.Position)
                .Select(f => f.Id)
                .ToListAsync(Ct)
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var problem = await Problems.AssertAsync(
            await admin.UploadAsync(
                type.Id,
                values:
                [
                    new { documentTypeFieldId = fields[0], value = "City office" },
                    new { documentTypeFieldId = fields[1], value = "   " },
                ]
            ),
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.Equal(
            "Number is required.",
            problem.GetProperty("errors").GetProperty("fieldValues[1].value")[0].GetString()
        );

        var doc = await (
            await admin.UploadAsync(
                type.Id,
                values: [new { documentTypeFieldId = fields[1], value = "  P1234567 " }]
            )
        ).BodyAsync(HttpStatusCode.Created);
        var field = Assert.Single(doc.GetProperty("fields").EnumerateArray());
        Assert.Equal(
            ("text", "P1234567"),
            (field.GetProperty("fieldType").GetString(), field.GetProperty("value").GetString())
        );
    }

    private static Task<List<(Guid, NotificationKind)>> NotificationsAsync(
        TestOrganization org,
        Guid documentId
    ) =>
        org.ReadAsync(async db =>
            (
                await db.Set<Notification>()
                    .Where(n => n.EntityId == documentId)
                    .Select(n => new { n.RecipientId, n.Type })
                    .ToListAsync(Ct)
            )
                .Select(n => (n.RecipientId, n.Type))
                .ToList()
        );

    private static async Task AssertAutomaticallyVerifiedAsync(
        TestOrganization org,
        Guid documentId,
        Guid? submittedTo = null
    )
    {
        var audit = await org.ReadAsync(db =>
            db.Set<AuditEvent>()
                .Where(e => e.EntityId == documentId && e.Action == "approval.auto-approved")
                .Select(e => e.Note)
                .ToListAsync(Ct)
        );
        Assert.Equal([DocumentsRules.AutoApprovalNote], audit);
        // NTF-08: the automatic step notifies nobody; only the earlier submission did.
        Assert.Equal(
            submittedTo is { } admin ? [(admin, NotificationKind.DocumentSubmitted)] : [],
            await NotificationsAsync(org, documentId)
        );
    }
}
