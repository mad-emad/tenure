using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Features.Notifications;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Notifications;

[Trait("Kind", "Integration")]
public sealed class NotificationsEndpointsTests(TestHost host)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "NTF-20")]
    public async Task Lists_own_notifications_with_unread_filter_and_current_actor_name()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var alice = await org.AddPersonAsync(Ct, "Alice Actor");
        var bob = await org.AddPersonAsync(Ct, "Bob Reader");
        var now = org.Api.Clock.GetUtcNow();

        await AddSampleNotificationsAsync(org, alice.Id, bob.Id, now);

        // NTF-04: rename Alice and verify Bob's notification shows her current name.
        await org.WriteAsync(
            async (_, db) =>
                (await db.Set<Employee>().SingleAsync(x => x.Id == alice.Id, Ct)).Rename(
                    "Alice Renamed"
                ),
            Ct
        );

        using var bobClient = await AuthedClient.ForAsync(bob, Ct);
        var all = await bobClient.GetFromJsonAsync<NotificationsPageResponse>(
            "/api/v1/me/notifications",
            JsonOptions,
            Ct
        );
        Assert.Equal(20, all!.PageSize);
        Assert.Equal(2, all.Total);
        Assert.Equal(1, all.UnreadCount);
        Assert.Equal("Alice Renamed", all.Items[0].ActorName);
        Assert.Equal("Hello", all.Items[0].DisplayValues["title"]);

        var unread = await bobClient.GetFromJsonAsync<NotificationsPageResponse>(
            "/api/v1/me/notifications?unread=true",
            JsonOptions,
            Ct
        );
        Assert.Single(unread!.Items);
        Assert.Equal(1, unread.UnreadCount);
    }

    [Fact]
    [Trait("Req", "NTF-22")]
    public async Task Mark_read_is_idempotent_returns_404_for_others_and_read_all_scopes_to_caller()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var bob = await org.AddPersonAsync(Ct, "Bob One");
        var cara = await org.AddPersonAsync(Ct, "Cara Two");
        var now = org.Api.Clock.GetUtcNow();
        var (bob1, cara1) = await SeedPairAsync(org, bob.Id, cara.Id, now);

        using var bobClient = await AuthedClient.ForAsync(bob, Ct);
        using var caraClient = await AuthedClient.ForAsync(cara, Ct);

        using var foreign = await bobClient.PostAsync(
            $"/api/v1/me/notifications/{cara1}/read",
            null,
            Ct
        );
        await Problems.AssertAsync(foreign, HttpStatusCode.NotFound, "common.not_found");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await bobClient.PostAsync($"/api/v1/me/notifications/{bob1}/read", null, Ct)
            ).StatusCode
        );
        var firstReadAt = await ReadAtOfAsync(org, bob1);
        Assert.NotNull(firstReadAt);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (
                await bobClient.PostAsync($"/api/v1/me/notifications/{bob1}/read", null, Ct)
            ).StatusCode
        );
        Assert.Equal(firstReadAt, await ReadAtOfAsync(org, bob1));

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await bobClient.PostAsync("/api/v1/me/notifications/read-all", null, Ct)).StatusCode
        );
        var bobAfter = await bobClient.GetFromJsonAsync<NotificationsPageResponse>(
            "/api/v1/me/notifications",
            JsonOptions,
            Ct
        );
        Assert.Equal(0, bobAfter!.UnreadCount);
        var caraAfter = await caraClient.GetFromJsonAsync<NotificationsPageResponse>(
            "/api/v1/me/notifications",
            JsonOptions,
            Ct
        );
        Assert.Equal(1, caraAfter!.UnreadCount);
    }

    private static Task AddSampleNotificationsAsync(
        TestOrganization org,
        Guid aliceId,
        Guid bobId,
        DateTimeOffset now
    ) =>
        org.WriteAsync(
            (_, db) =>
            {
                var read = new Notification(
                    bobId,
                    NotificationKind.PraiseReceived,
                    "Praise",
                    Guid.CreateVersion7(),
                    aliceId,
                    """{"badge":"HighFive"}""",
                    now.AddMinutes(-30)
                );
                read.MarkRead(now.AddMinutes(-10));
                db.AddRange(
                    read,
                    new Notification(
                        bobId,
                        NotificationKind.AnnouncementPosted,
                        "Announcement",
                        Guid.CreateVersion7(),
                        aliceId,
                        """{"title":"Hello"}""",
                        now.AddMinutes(-5)
                    ),
                    new Notification(
                        aliceId,
                        NotificationKind.AnnouncementPosted,
                        "Announcement",
                        Guid.CreateVersion7(),
                        bobId,
                        """{"title":"Secret"}""",
                        now.AddMinutes(-2)
                    )
                );
                return Task.CompletedTask;
            },
            Ct
        );

    private static async Task<(Guid Bob1, Guid Cara1)> SeedPairAsync(
        TestOrganization org,
        Guid bobId,
        Guid caraId,
        DateTimeOffset now
    )
    {
        var bob1 = new Notification(
            bobId,
            NotificationKind.PraiseReceived,
            "Praise",
            Guid.CreateVersion7(),
            caraId,
            "{}",
            now.AddMinutes(-10)
        );
        var bob2 = new Notification(
            bobId,
            NotificationKind.PraiseReceived,
            "Praise",
            Guid.CreateVersion7(),
            caraId,
            "{}",
            now.AddMinutes(-5)
        );
        var cara1 = new Notification(
            caraId,
            NotificationKind.PraiseReceived,
            "Praise",
            Guid.CreateVersion7(),
            bobId,
            "{}",
            now.AddMinutes(-3)
        );
        await org.WriteAsync(
            (_, db) =>
            {
                db.AddRange(bob1, bob2, cara1);
                return Task.CompletedTask;
            },
            Ct
        );
        return (bob1.Id, cara1.Id);
    }

    private static Task<DateTimeOffset?> ReadAtOfAsync(TestOrganization org, Guid id) =>
        org.ReadAsync(db =>
            db.Set<Notification>().Where(n => n.Id == id).Select(n => n.ReadAt).SingleAsync(Ct)
        );
}
