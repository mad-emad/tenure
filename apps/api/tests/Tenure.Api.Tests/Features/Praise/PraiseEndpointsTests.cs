using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Activity;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.Praise;
using Tenure.Api.Features.Praise.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Praise;

[Trait("Kind", "Integration")]
public sealed class PraiseEndpointsTests(TestHost host)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "PRS-01")]
    public async Task Giving_praise_refuses_self_ended_and_invalid_badge()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var giver = await org.AddPersonAsync(Ct, "Gina Giver");
        var ended = await org.AddPersonAsync(Ct, "Eddie Former");
        var past = DateOnly.FromDateTime(org.Api.Clock.GetUtcNow().UtcDateTime).AddDays(-5);
        await org.WriteAsync(
            async (_, db) =>
            {
                var e = await db.Set<Employee>().SingleAsync(x => x.Id == ended.Id, Ct);
                db.Entry(e).Property(x => x.JoiningDate).CurrentValue = past.AddDays(-30);
                e.EndEmployment(past, EmploymentEndReason.Resigned);
            },
            Ct
        );
        using var client = await AuthedClient.ForAsync(giver, Ct);

        using var selfResp = await PostPraiseAsync(client, giver.Id, "highFive", "Nice job me");
        var selfProblem = await Problems.AssertAsync(
            selfResp,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
        Assert.Contains(
            "You cannot praise yourself.",
            selfProblem.ToString(),
            StringComparison.Ordinal
        );

        using var endedResp = await PostPraiseAsync(client, ended.Id, "highFive", "Thanks");
        await Problems.AssertAsync(
            endedResp,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );

        using var badBadge = await PostPraiseAsync(client, org.Admin.Id, "madeUpBadge", "Thanks");
        await Problems.AssertAsync(badBadge, HttpStatusCode.BadRequest, "common.malformed_request");
    }

    private static Task<HttpResponseMessage> PostPraiseAsync(
        HttpClient client,
        Guid recipientId,
        string badge,
        string message
    ) =>
        client.PostAsJsonAsync(
            "/api/v1/praise",
            new
            {
                recipientId,
                badge,
                message,
            },
            Ct
        );

    [Fact]
    [Trait("Req", "PRS-05")]
    public async Task Giving_praise_notifies_recipient_and_allows_repeats()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var giver = await org.AddPersonAsync(Ct, "Gina Giver");
        var receiver = await org.AddPersonAsync(Ct, "Rami Receiver");
        using var client = await AuthedClient.ForAsync(giver, Ct);

        using var first = await client.PostAsJsonAsync(
            "/api/v1/praise",
            new
            {
                recipientId = receiver.Id,
                badge = "teamPlayer",
                message = "Saved the deploy.",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var item = (await first.Content.ReadFromJsonAsync<PraiseItem>(JsonOptions, Ct))!;
        Assert.Equal(PraiseBadge.TeamPlayer, item.Badge);

        // PRS-06: no limit on praising the same person again.
        using var second = await client.PostAsJsonAsync(
            "/api/v1/praise",
            new
            {
                recipientId = receiver.Id,
                badge = "highFive",
                message = "And the docs too!",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);

        var notified = await org.ReadAsync(db =>
            db.Set<Notification>()
                .Where(n =>
                    n.RecipientId == receiver.Id && n.Type == NotificationKind.PraiseReceived
                )
                .CountAsync(Ct)
        );
        Assert.Equal(2, notified);
    }

    [Fact]
    [Trait("Req", "PRS-04")]
    public async Task Recipient_cannot_delete_but_giver_and_admin_can()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var giver = await org.AddPersonAsync(Ct, "Gina Giver");
        var receiver = await org.AddPersonAsync(Ct, "Rami Receiver");
        using var giverClient = await AuthedClient.ForAsync(giver, Ct);
        using var receiverClient = await AuthedClient.ForAsync(receiver, Ct);
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);

        var p1 = (
            await (
                await giverClient.PostAsJsonAsync(
                    "/api/v1/praise",
                    new
                    {
                        recipientId = receiver.Id,
                        badge = "risingStar",
                        message = "Great work",
                    },
                    Ct
                )
            ).Content.ReadFromJsonAsync<PraiseItem>(JsonOptions, Ct)
        )!;
        var p2 = (
            await (
                await giverClient.PostAsJsonAsync(
                    "/api/v1/praise",
                    new
                    {
                        recipientId = receiver.Id,
                        badge = "customerHero",
                        message = "Awesome",
                    },
                    Ct
                )
            ).Content.ReadFromJsonAsync<PraiseItem>(JsonOptions, Ct)
        )!;

        using var refused = await receiverClient.DeleteAsync($"/api/v1/praise/{p1.Id}", Ct);
        await Problems.AssertAsync(refused, HttpStatusCode.Forbidden, "common.forbidden");

        using var byGiver = await giverClient.DeleteAsync($"/api/v1/praise/{p1.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, byGiver.StatusCode);

        using var byAdmin = await adminClient.DeleteAsync($"/api/v1/praise/{p2.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, byAdmin.StatusCode);
    }

    [Fact]
    [Trait("Req", "PRS-07")]
    public async Task Feed_defaults_to_ten_per_page_and_filters_by_recipient_badge_and_search()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var giver = await org.AddPersonAsync(Ct, "Gina Giver");
        var r1 = await org.AddPersonAsync(Ct, "Rami One");
        var r2 = await org.AddPersonAsync(Ct, "Rosa Two");
        using var client = await AuthedClient.ForAsync(giver, Ct);

        await client.PostAsJsonAsync(
            "/api/v1/praise",
            new
            {
                recipientId = r1.Id,
                badge = "topPerformer",
                message = "Database tune-up",
            },
            Ct
        );
        await client.PostAsJsonAsync(
            "/api/v1/praise",
            new
            {
                recipientId = r2.Id,
                badge = "highFive",
                message = "Helpful onboarding",
            },
            Ct
        );

        var page = await client.GetFromJsonAsync<PagedResponse<PraiseItem>>(
            $"/api/v1/praise?recipientId={r1.Id}&badge=topPerformer&q=Database",
            JsonOptions,
            Ct
        );
        Assert.Equal(10, page!.PageSize);
        Assert.Equal(r1.Id, Assert.Single(page.Items).RecipientId);
    }

    [Fact]
    [Trait("Req", "ACT-07")]
    public async Task The_audit_trail_finds_praise_by_badge_and_recipient_after_it_is_removed()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var giver = await org.AddPersonAsync(Ct, "Gina Giver");
        var receiver = await org.AddPersonAsync(Ct, "Rami Receiver");
        using var giverClient = await AuthedClient.ForAsync(giver, Ct);
        using var adminClient = await AuthedClient.ForAsync(org.Admin, Ct);

        using var given = await PostPraiseAsync(
            giverClient,
            receiver.Id,
            "teamPlayer",
            "Saved the deploy."
        );
        var praise = (await given.Content.ReadFromJsonAsync<PraiseItem>(JsonOptions, Ct))!;
        using var removed = await giverClient.DeleteAsync($"/api/v1/praise/{praise.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        var found = await adminClient.GetFromJsonAsync<PagedResponse<ListActivity.Item>>(
            "/api/v1/activity?q=team%20player%20for%20rami&sort=action",
            Ct
        );
        Assert.Equal(
            ["praise.created", "praise.deleted"],
            found!.Items.Select(e => e.Action),
            StringComparer.Ordinal
        );
        Assert.All(found.Items, e => Assert.Equal("Team Player for Rami Receiver", e.EntityLabel));
    }
}
