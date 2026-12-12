using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Comments;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

[Trait("Kind", "Integration")]
public sealed class ListAnnouncementCommentsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "NTF-03")]
    public async Task A_comment_id_opens_the_page_that_holds_the_comment_or_its_thread()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var post = await org.AddAnnouncementAsync(org.Admin.Id, "News", "Body", ct: Ct);
        await org.AddCommentsAsync(post, org.Admin.Id, 21, ct: Ct);
        using var client = await AuthedClient.ForAsync(org.Admin, Ct);
        var root = $"/api/v1/announcements/{post}/comments";

        var first = await client.GetJsonAsync<PagedResponse<AnnouncementCommentResponse>>(root);
        var second = await client.GetJsonAsync<PagedResponse<AnnouncementCommentResponse>>(
            $"{root}?page=2"
        );
        var onPageTwo = Assert.Single(second.Items).Id;
        var reply = Assert.Single(
            await org.AddCommentsAsync(post, org.Admin.Id, 1, parentId: onPageTwo, ct: Ct)
        );

        var byComment = await client.GetJsonAsync<PagedResponse<AnnouncementCommentResponse>>(
            $"{root}?commentId={onPageTwo}"
        );
        Assert.Equal(2, byComment.Page);
        Assert.Equal(onPageTwo, Assert.Single(byComment.Items).Id);

        var byReply = await client.GetJsonAsync<PagedResponse<AnnouncementCommentResponse>>(
            $"{root}?commentId={reply}"
        );
        Assert.Equal(2, byReply.Page);
        Assert.Equal(reply, Assert.Single(Assert.Single(byReply.Items).Replies).Id);

        // The comment id wins over the page; an id that is gone leaves the page as asked.
        var onPageOne = first.Items[^1].Id;
        var back = await client.GetJsonAsync<PagedResponse<AnnouncementCommentResponse>>(
            $"{root}?page=2&commentId={onPageOne}"
        );
        Assert.Equal(1, back.Page);
        Assert.Contains(back.Items, c => c.Id == onPageOne);
        var gone = await client.GetJsonAsync<PagedResponse<AnnouncementCommentResponse>>(
            $"{root}?page=2&commentId={Guid.CreateVersion7()}"
        );
        Assert.Equal(2, gone.Page);
    }
}
