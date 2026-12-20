using System.Net;
using Tenure.Api.Features.Announcements;
using Tenure.Api.Features.Announcements.Comments;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Announcements;

/// <summary>
/// Everything a person does on an announcement needs them to be in its audience right now
/// (AUTHZ-08, AUTHZ-18, ANN-04): someone who moved out gets 403 on every route, their own
/// comment included.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class AnnouncementAudienceTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string> Actions =>
        [
            "list comments",
            "comment",
            "reply",
            "like the post",
            "unlike the post",
            "like a comment",
            "unlike a comment",
            "list likers",
            "list comment likers",
            "list mentionable people",
            "edit own comment",
            "attach to own comment",
            "remove own attachment",
            "delete own comment",
        ];

    [Theory]
    [MemberData(nameof(Actions))]
    [Trait("Req", "AUTHZ-18")]
    public async Task Someone_who_left_the_audience_is_refused(string action)
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var sales = await org.AddDepartmentAsync("Sales", Ct);
        var sam = await org.AddPersonAsync(Ct, "Sam Seller");
        await org.AssignDepartmentAsync(sam.Id, sales, Ct);
        var post = await org.AddAnnouncementAsync(
            org.Admin.Id,
            "Sales kickoff",
            "Targets",
            AudienceScope.Department,
            [sales],
            ct: Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var client = await AuthedClient.ForAsync(sam, Ct);
        var adminComment = await CommentAsync(admin, post, "Welcome, everyone");
        var own = await CommentAsync(client, post, "Glad to be here");
        using var upload = await client.PostAsync(
            $"/api/v1/announcements/{post}/comments/{own}/attachments",
            AnnouncementBuilders.PdfForm("notes.pdf"),
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var file = (await upload.BodyAsync<AttachmentResponse>()).Id;

        await org.AssignDepartmentAsync(sam.Id, null, Ct);

        using var response = await SendAsync(
            client,
            action,
            new Targets(post, adminComment, own, file, org.Admin.Id)
        );

        await Problems.AssertAsync(response, HttpStatusCode.Forbidden, "common.forbidden");
    }

    private sealed record Targets(Guid Post, Guid AdminComment, Guid Own, Guid File, Guid Admin);

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        string action,
        Targets at
    )
    {
        var root = $"/api/v1/announcements/{at.Post}";
        return action switch
        {
            "list comments" => await client.GetAsync($"{root}/comments", Ct),
            "comment" => await client.PostAsJsonAsync(
                $"{root}/comments",
                new { body = "Still here?" },
                Ct
            ),
            "reply" => await client.PostAsJsonAsync(
                $"{root}/comments",
                new { body = "Thanks", parentCommentId = at.AdminComment },
                Ct
            ),
            "like the post" => await client.PostAsync($"{root}/like", null, Ct),
            "unlike the post" => await client.DeleteAsync($"{root}/like", Ct),
            "like a comment" => await client.PostAsync(
                $"{root}/comments/{at.AdminComment}/like",
                null,
                Ct
            ),
            "unlike a comment" => await client.DeleteAsync(
                $"{root}/comments/{at.AdminComment}/like",
                Ct
            ),
            "list likers" => await client.GetAsync($"{root}/likes", Ct),
            "list comment likers" => await client.GetAsync(
                $"{root}/comments/{at.AdminComment}/likes",
                Ct
            ),
            "list mentionable people" => await client.GetAsync($"{root}/mentionable", Ct),
            "edit own comment" => await client.PutAsJsonAsync(
                $"{root}/comments/{at.Own}",
                new { body = $"Hello @[{at.Admin}]" },
                Ct
            ),
            "attach to own comment" => await client.PostAsync(
                $"{root}/comments/{at.Own}/attachments",
                AnnouncementBuilders.PdfForm("more.pdf"),
                Ct
            ),
            "remove own attachment" => await client.DeleteAsync(
                $"{root}/comments/{at.Own}/attachments/{at.File}",
                Ct
            ),
            "delete own comment" => await client.DeleteAsync($"{root}/comments/{at.Own}", Ct),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
        };
    }

    private static async Task<Guid> CommentAsync(HttpClient client, Guid post, string body)
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/v1/announcements/{post}/comments",
            new { body },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.BodyAsync<AnnouncementCommentResponse>()).Id;
    }
}
