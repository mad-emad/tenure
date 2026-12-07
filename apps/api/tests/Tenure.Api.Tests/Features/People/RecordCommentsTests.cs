using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.People.RecordComments;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.People;

/// <summary>Record comments on people and companies (02-rules/people.md PPL-70 to PPL-73, X-83).</summary>
[Trait("Kind", "Integration")]
public sealed class RecordCommentsTests(TestHost host)
{
    private const string Comments = "/api/v1/record-comments";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PPL-71")]
    public async Task A_comment_mentioning_an_admin_notifies_them()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync(
            Comments,
            new { employeeId = sam.Id, body = $"Please check with @[{bo.Id}]." },
            Ct
        );

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var comment = await created.BodyAsync<RecordCommentResponse>();
        Assert.Equal(bo.Id, Assert.Single(comment.Mentions).Id);
        Assert.Equal((true, true), (comment.Can.Edit, comment.Can.Delete));
        var notification = await org.ReadAsync(db =>
            db.Set<Notification>().SingleAsync(n => n.RecipientId == bo.Id, Ct)
        );
        Assert.Equal(NotificationKind.MentionedInComment, notification.Type);
        Assert.Equal(["comment.created"], await org.ActionsAsync(comment.Id));
    }

    [Fact]
    [Trait("Req", "PPL-71")]
    public async Task Mentioning_someone_who_is_not_an_admin_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var response = await admin.PostAsJsonAsync(
            Comments,
            new { employeeId = sam.Id, body = $"Ask @[{sam.Id}]." },
            Ct
        );

        var problem = await Problems.AssertAsync(
            response,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.True(problem.GetProperty("errors").TryGetProperty("body", out _));
    }

    [Fact]
    [Trait("Req", "PPL-72")]
    public async Task Only_the_author_edits_and_any_admin_deletes()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bo = await org.AddPersonAsync(Ct, "Bo Admin", admin: true);
        using var ada = await AuthedClient.ForAsync(org.Admin, Ct);
        using var other = await AuthedClient.ForAsync(bo, Ct);
        using var created = await ada.PostAsJsonAsync(
            Comments,
            new { companyId = org.CompanyId, body = "Renewal in May." },
            Ct
        );
        var id = (await created.BodyAsync<RecordCommentResponse>()).Id;

        using var refused = await other.PutAsJsonAsync(
            $"{Comments}/{id}",
            new { body = "No." },
            Ct
        );
        org.Api.Clock.Advance(TimeSpan.FromMinutes(5));
        using var edited = await ada.PutAsJsonAsync(
            $"{Comments}/{id}",
            new { body = "Renewal in June." },
            Ct
        );
        using var listed = await other.GetAsync($"{Comments}?companyId={org.CompanyId}", Ct);
        using var deleted = await other.DeleteAsync($"{Comments}/{id}", Ct);

        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var item = Assert.Single(
            (await listed.BodyAsync<PagedResponse<RecordCommentResponse>>()).Items
        );
        Assert.Equal("Renewal in June.", item.Body);
        Assert.NotNull(item.EditedAt);
        Assert.Equal((false, true), (item.Can.Edit, item.Can.Delete));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.False(await org.ReadAsync(db => db.Set<Comment>().AnyAsync(c => c.Id == id, Ct)));
    }

    [Fact]
    [Trait("Req", "PPL-73")]
    public async Task Comments_are_listed_newest_first()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sam = await org.AddPersonAsync(Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        foreach (var body in new[] { "First", "Second", "Third" })
        {
            using var created = await admin.PostAsJsonAsync(
                Comments,
                new { employeeId = sam.Id, body },
                Ct
            );
            org.Api.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        using var listed = await admin.GetAsync($"{Comments}?employeeId={sam.Id}", Ct);

        var page = await listed.BodyAsync<PagedResponse<RecordCommentResponse>>();
        Assert.Equal(["Third", "Second", "First"], page.Items.Select(c => c.Body).ToArray());
        Assert.Equal(20, page.PageSize);
    }
}
