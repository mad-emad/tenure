using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Activity;
using Tenure.Api.Features.Announcements;
using Tenure.Api.Features.Announcements.Comments;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

[Trait("Kind", "Integration")]
public sealed class AnnouncementCommentsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "ANN-11")]
    public async Task Replies_go_one_level_deep_and_refuse_replying_to_a_reply_or_other_post()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var postA = await org.AddAnnouncementAsync(org.Admin.Id, "Post A", "Body A", ct: Ct);
        var postB = await org.AddAnnouncementAsync(org.Admin.Id, "Post B", "Body B", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var c1 = await admin.PostAsJsonAsync(
            $"/api/v1/announcements/{postA}/comments",
            new { body = "Top level" },
            Ct
        );
        var top = await c1.BodyAsync<AnnouncementCommentResponse>();

        using var r1 = await admin.PostAsJsonAsync(
            $"/api/v1/announcements/{postA}/comments",
            new { body = "First reply", parentCommentId = top.Id },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        var reply = await r1.BodyAsync<AnnouncementCommentResponse>();

        using var nested = await admin.PostAsJsonAsync(
            $"/api/v1/announcements/{postA}/comments",
            new { body = "Too deep", parentCommentId = reply.Id },
            Ct
        );
        await Problems.AssertAsync(nested, HttpStatusCode.BadRequest, "common.validation_failed");

        using var cross = await admin.PostAsJsonAsync(
            $"/api/v1/announcements/{postB}/comments",
            new { body = "Wrong post", parentCommentId = top.Id },
            Ct
        );
        await Problems.AssertAsync(cross, HttpStatusCode.BadRequest, "common.validation_failed");

        var list = await admin.GetFromJsonAsync<PagedResponse<AnnouncementCommentResponse>>(
            $"/api/v1/announcements/{postA}/comments",
            Ct
        );
        Assert.Equal(20, list!.PageSize);
        var item = Assert.Single(list.Items);
        Assert.Equal("First reply", Assert.Single(item.Replies).Body);
    }

    [Fact]
    [Trait("Req", "ANN-12")]
    public async Task Comment_author_edits_and_deleting_top_level_removes_replies_and_files()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Commenter");
        var postId = await org.AddAnnouncementAsync(org.Admin.Id, "News", "Body", ct: Ct);
        using var samClient = await AuthedClient.ForAsync(sam, Ct);
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);

        var top = await (
            await samClient.PostAsJsonAsync(
                $"/api/v1/announcements/{postId}/comments",
                new { body = "Original" },
                Ct
            )
        ).BodyAsync<AnnouncementCommentResponse>();
        var reply = await (
            await adminClient.PostAsJsonAsync(
                $"/api/v1/announcements/{postId}/comments",
                new { body = "Reply", parentCommentId = top.Id },
                Ct
            )
        ).BodyAsync<AnnouncementCommentResponse>();

        using var upload = await adminClient.PostAsync(
            $"/api/v1/announcements/{postId}/comments/{reply.Id}/attachments",
            AnnouncementBuilders.PdfForm("reply.pdf"),
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var file = await upload.BodyAsync<AttachmentResponse>();

        // Admin cannot edit Sam's comment (ANN-12).
        using var adminEdit = await adminClient.PutAsJsonAsync(
            $"/api/v1/announcements/{postId}/comments/{top.Id}",
            new { body = "Nope" },
            Ct
        );
        await Problems.AssertAsync(adminEdit, HttpStatusCode.Forbidden, "common.forbidden");

        using var samEdit = await samClient.PutAsJsonAsync(
            $"/api/v1/announcements/{postId}/comments/{top.Id}",
            new { body = "Edited by Sam" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, samEdit.StatusCode);

        // Admin deletes top-level comment -> reply and reply attachment are removed too.
        using var deleted = await adminClient.DeleteAsync(
            $"/api/v1/announcements/{postId}/comments/{top.Id}",
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(
            await org.ReadAsync(db =>
                db.Set<AnnouncementComment>().AnyAsync(c => c.Id == reply.Id, Ct)
            )
        );
        Assert.False(
            await org.ReadAsync(db => db.Set<StoredFile>().AnyAsync(f => f.Id == file.Id, Ct))
        );
    }

    [Fact]
    [Trait("Req", "ANN-13")]
    public async Task Liking_is_idempotent_lists_likers_and_unlike_removes_it()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Liker");
        var postId = await org.AddAnnouncementAsync(org.Admin.Id, "Cheers", "Body", ct: Ct);
        using var samClient = await AuthedClient.ForAsync(sam, Ct);

        // Two simultaneous likes leave one row and both return current state.
        var likes = await Task.WhenAll(
            samClient.PostAsync($"/api/v1/announcements/{postId}/like", null, Ct),
            samClient.PostAsync($"/api/v1/announcements/{postId}/like", null, Ct)
        );
        foreach (var resp in likes)
        {
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var state = await resp.BodyAsync<LikeStateResponse>();
            Assert.True(state.Liked);
            Assert.Equal(1, state.LikeCount);
            resp.Dispose();
        }

        var likers = await samClient.GetFromJsonAsync<PagedResponse<LikerItem>>(
            $"/api/v1/announcements/{postId}/likes",
            Ct
        );
        Assert.Equal(sam.Id, Assert.Single(likers!.Items).EmployeeId);

        using var unliked = await samClient.DeleteAsync($"/api/v1/announcements/{postId}/like", Ct);
        Assert.Equal(HttpStatusCode.NoContent, unliked.StatusCode);
        var after = await samClient.GetJsonAsync<AnnouncementResponse>(
            $"/api/v1/announcements/{postId}"
        );
        Assert.Equal(0, after!.LikeCount);
        Assert.False(after.LikedByMe);
    }

    [Fact]
    [Trait("Req", "ANN-20")]
    public async Task Mentions_refuse_outsiders_and_edit_notifies_only_newly_mentioned()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var dept = await org.AddDepartmentAsync("Engineering", Ct);
        var in1 = await org.AddPersonAsync(Ct, "Ines Eng");
        var in2 = await org.AddPersonAsync(Ct, "Ivan Eng");
        var outsider = await org.AddPersonAsync(Ct, "Ollie Sales");
        await org.AssignDepartmentAsync(in1.Id, dept, Ct);
        await org.AssignDepartmentAsync(in2.Id, dept, Ct);

        var postId = await org.AddAnnouncementAsync(
            org.Admin.Id,
            "Eng update",
            "Body",
            AudienceScope.Department,
            [dept],
            ct: Ct
        );
        using var in1Client = await AuthedClient.ForAsync(in1, Ct);

        // Mention picker returns only people who can see the announcement (excludes Ollie).
        var picker = await in1Client.GetFromJsonAsync<List<MentionablePerson>>(
            $"/api/v1/announcements/{postId}/mentionable",
            Ct
        );
        Assert.Contains(picker!, p => p.Id == in2.Id);
        Assert.DoesNotContain(picker!, p => p.Id == outsider.Id);

        // Mentioning an outsider is refused with 400 (ANN-20).
        using var bad = await in1Client.PostAsJsonAsync(
            $"/api/v1/announcements/{postId}/comments",
            new { body = $"Hello @[{outsider.Id}]" },
            Ct
        );
        await Problems.AssertAsync(bad, HttpStatusCode.BadRequest, "common.validation_failed");

        await AssertMentionNotificationsOnCreateAndEditAsync(
            org,
            in1Client,
            postId,
            in1.Id,
            in2.Id
        );
    }

    [Fact]
    [Trait("Req", "ACT-07")]
    public async Task The_audit_trail_finds_comment_events_by_their_announcement()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var post = await org.AddAnnouncementAsync(
            org.Admin.Id,
            "Quarterly kickoff",
            "Body",
            ct: Ct
        );
        using var client = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await client.PostAsJsonAsync(
            $"/api/v1/announcements/{post}/comments",
            new { body = "See you there" },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var comment = await created.BodyAsync<AnnouncementCommentResponse>();
        using var deleted = await client.DeleteAsync(
            $"/api/v1/announcements/{post}/comments/{comment.Id}",
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var found = await client.GetJsonAsync<PagedResponse<ListActivity.Item>>(
            "/api/v1/activity?q=comment%20on%20quarterly&sort=action"
        );
        Assert.Equal(
            ["announcement-comment.created", "announcement-comment.deleted"],
            found.Items.Select(e => e.Action),
            StringComparer.Ordinal
        );
        Assert.All(found.Items, e => Assert.Equal("Comment on Quarterly kickoff", e.EntityLabel));
    }

    private static async Task AssertMentionNotificationsOnCreateAndEditAsync(
        TestOrganization org,
        HttpClient client,
        Guid postId,
        Guid authorId,
        Guid addedId
    )
    {
        // Mentioning self + Admin notifies only Admin (ANN-21).
        var created = await (
            await client.PostAsJsonAsync(
                $"/api/v1/announcements/{postId}/comments",
                new { body = $"Ping @[{org.Admin.Id}] and @[{authorId}]" },
                Ct
            )
        ).BodyAsync<AnnouncementCommentResponse>();

        // Editing keeps Admin and adds addedId -> only addedId receives a new notification (ANN-21).
        using var edited = await client.PutAsJsonAsync(
            $"/api/v1/announcements/{postId}/comments/{created.Id}",
            new { body = $"Ping @[{org.Admin.Id}] and @[{addedId}]" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);

        var notified = await org.ReadAsync(db =>
            db.Set<Notification>()
                .Where(n =>
                    n.Type == NotificationKind.MentionedInAnnouncement && n.EntityId == postId
                )
                .Select(n => n.RecipientId)
                .ToListAsync(Ct)
        );
        Assert.Equal(2, notified.Count);
        Assert.Equal(1, notified.Count(id => id == org.Admin.Id));
        Assert.Equal(1, notified.Count(id => id == addedId));
        Assert.DoesNotContain(authorId, notified);
    }
}
