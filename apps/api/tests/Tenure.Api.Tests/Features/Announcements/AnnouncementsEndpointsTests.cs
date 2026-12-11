using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

[Trait("Kind", "Integration")]
public sealed class AnnouncementsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ANN-01")]
    public async Task Only_admins_can_post_and_publishing_notifies_the_audience()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Staff");
        using var staffClient = await AuthedClient.ForAsync(sam, Ct);
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);

        using var refused = await staffClient.PostAsJsonAsync(
            "/api/v1/announcements",
            new
            {
                title = "Hello",
                body = "Body",
                audienceScope = "everyone",
            },
            Ct
        );
        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");

        using var created = await adminClient.PostAsJsonAsync(
            "/api/v1/announcements",
            new
            {
                title = "Office hours",
                body = "Open at 9.",
                audienceScope = "everyone",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var post = await created.BodyAsync<AnnouncementResponse>();

        var notifications = await org.ReadAsync(db =>
            db.Set<Notification>()
                .Where(n => n.EntityId == post.Id && n.Type == NotificationKind.AnnouncementPosted)
                .Select(n => n.RecipientId)
                .ToListAsync(Ct)
        );
        Assert.Equal([sam.Id], notifications);
    }

    [Fact]
    [Trait("Req", "ANN-03")]
    public async Task Scoped_audience_requires_ids_and_everyone_forbids_them()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var emptyDept = await admin.PostAsJsonAsync(
            "/api/v1/announcements",
            new
            {
                title = "Sales news",
                body = "Body",
                audienceScope = "department",
                audienceIds = Array.Empty<Guid>(),
            },
            Ct
        );
        await Problems.AssertAsync(
            emptyDept,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );

        using var extraEveryone = await admin.PostAsJsonAsync(
            "/api/v1/announcements",
            new
            {
                title = "All",
                body = "Body",
                audienceScope = "everyone",
                audienceIds = new[] { org.CompanyId },
            },
            Ct
        );
        await Problems.AssertAsync(
            extraEveryone,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
    }

    [Fact]
    [Trait("Req", "ANN-04")]
    public async Task Moving_departments_changes_visible_announcements_immediately()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sales = await org.AddDepartmentAsync("Sales", Ct);
        var support = await org.AddDepartmentAsync("Support", Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Mover");
        await org.AssignDepartmentAsync(sam.Id, sales, Ct);

        var salesPost = await org.AddAnnouncementAsync(
            org.Admin.Id,
            "Sales kickoff",
            "Targets",
            AudienceScope.Department,
            [sales],
            ct: Ct
        );
        var supportPost = await org.AddAnnouncementAsync(
            org.Admin.Id,
            "Support rota",
            "Hours",
            AudienceScope.Department,
            [support],
            ct: Ct
        );

        using var samClient = await AuthedClient.ForAsync(sam, Ct);
        var before = await samClient.GetJsonAsync<PagedResponse<ListAnnouncements.Item>>(
            "/api/v1/announcements"
        );
        Assert.Equal([salesPost], before!.Items.Select(a => a.Id));
        using var hiddenBefore = await samClient.GetAsync(
            $"/api/v1/announcements/{supportPost}",
            Ct
        );
        await Problems.AssertAsync(hiddenBefore, HttpStatusCode.Forbidden, "common.forbidden");

        await org.AssignDepartmentAsync(sam.Id, support, Ct);

        var after = await samClient.GetJsonAsync<PagedResponse<ListAnnouncements.Item>>(
            "/api/v1/announcements"
        );
        Assert.Equal([supportPost], after!.Items.Select(a => a.Id));
        using var hiddenAfter = await samClient.GetAsync($"/api/v1/announcements/{salesPost}", Ct);
        await Problems.AssertAsync(hiddenAfter, HttpStatusCode.Forbidden, "common.forbidden");
    }

    [Fact]
    [Trait("Req", "ANN-07")]
    public async Task Only_the_author_edits_even_after_demotion_while_any_admin_deletes()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var author = await org.AddPersonAsync(Ct, "Alex Author", admin: true);
        var postId = await org.AddAnnouncementAsync(
            author.Id,
            "Initial",
            "Body",
            backdatedCreatedAt: org.Api.Clock.GetUtcNow().AddMinutes(-10),
            ct: Ct
        );

        // Another Admin cannot edit, only delete (ANN-07, ANN-08).
        using var otherAdmin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var adminEdit = await otherAdmin.PutAsJsonAsync(
            $"/api/v1/announcements/{postId}",
            new
            {
                title = "Hijack",
                body = "No",
                audienceScope = "everyone",
            },
            Ct
        );
        await Problems.AssertAsync(adminEdit, HttpStatusCode.Forbidden, "common.forbidden");

        // Demote the author to Employee: they still see and edit their own announcement.
        await org.WriteAsync(
            async (_, db) =>
            {
                var account = await db.Set<Account>().SingleAsync(a => a.Id == author.Id, Ct);
                account.ChangeKind(AccountKind.Employee);
            },
            Ct
        );
        using var demotedAuthor = await AuthedClient.ForAsync(author, Ct);
        using var edited = await demotedAuthor.PutAsJsonAsync(
            $"/api/v1/announcements/{postId}",
            new
            {
                title = "Updated",
                body = "New body",
                audienceScope = "everyone",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var updated = await edited.BodyAsync<AnnouncementResponse>();
        Assert.Equal("Updated", updated.Title);
        Assert.NotNull(updated.EditedAt);

        using var deleted = await otherAdmin.DeleteAsync($"/api/v1/announcements/{postId}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    [Trait("Req", "ANN-08")]
    public async Task Attachment_download_follows_audience_and_delete_cleans_up_files()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var dept = await org.AddDepartmentAsync("Design", Ct);
        var insider = await org.AddPersonAsync(Ct, "Ina Insider");
        var outsider = await org.AddPersonAsync(Ct, "Otto Outsider");
        await org.AssignDepartmentAsync(insider.Id, dept, Ct);

        var postId = await org.AddAnnouncementAsync(
            org.Admin.Id,
            "Design spec",
            "Attached",
            AudienceScope.Department,
            [dept],
            ct: Ct
        );

        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var upload = await admin.PostAsync(
            $"/api/v1/announcements/{postId}/attachments",
            AnnouncementBuilders.PdfForm(),
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var file = await upload.BodyAsync<AttachmentResponse>();

        using var inClient = await AuthedClient.ForAsync(insider, Ct);
        using var outClient = await AuthedClient.ForAsync(outsider, Ct);
        Assert.Equal(HttpStatusCode.OK, (await inClient.GetAsync(file.Url, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await outClient.GetAsync(file.Url, Ct)).StatusCode);

        using var removed = await admin.DeleteAsync($"/api/v1/announcements/{postId}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.False(
            await org.ReadAsync(db => db.Set<StoredFile>().AnyAsync(f => f.Id == file.Id, Ct))
        );
    }

    [Fact]
    [Trait("Req", "ANN-09")]
    public async Task Feed_defaults_to_ten_per_page_and_searches_title_and_body()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        await org.AddAnnouncementAsync(org.Admin.Id, "Holiday memo", "Quiet week", ct: Ct);
        await org.AddAnnouncementAsync(org.Admin.Id, "Policy note", "Travel allowance", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var page = await admin.GetJsonAsync<PagedResponse<ListAnnouncements.Item>>(
            "/api/v1/announcements?q=allowance"
        );
        Assert.Equal(10, page!.PageSize);
        Assert.Equal("Policy note", Assert.Single(page.Items).Title);
    }
}
