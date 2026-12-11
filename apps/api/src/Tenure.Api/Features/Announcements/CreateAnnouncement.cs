using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>POST /api/v1/announcements</c>: Admins publish an announcement to an audience, notifying
/// everyone currently in the audience (except the author) and anyone newly mentioned (ANN-01 to
/// ANN-06, ANN-20, ANN-21).
/// </summary>
public static class CreateAnnouncement
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateAnnouncement))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<AnnouncementResponse>> Handle(
        AnnouncementRequest request,
        AppDbContext db,
        Access access,
        CurrentUser user,
        OrgClock clock,
        INotifier notifier,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var scope = request.AudienceScope!.Value;
        var audienceIds = await AnnouncementAccess.ResolveAudienceAsync(
            db,
            scope,
            request.AudienceIds,
            ct
        );
        var announcement = new Announcement(
            user.EmployeeId,
            request.Title,
            request.Body,
            scope,
            audienceIds
        );
        db.Add(announcement);

        await AnnouncementAccess.SyncAnnouncementMentionsAsync(
            db,
            access,
            clock,
            notifier,
            announcement,
            ct
        );

        var recipients = await AnnouncementAccess.AudienceRecipientsAsync(
            db,
            clock,
            scope,
            audienceIds,
            ct
        );
        var target = new NotificationTarget(
            nameof(Announcement),
            announcement.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["title"] = announcement.Title,
            }
        );
        foreach (var recipientId in recipients)
        {
            if (recipientId != announcement.AuthorId)
            {
                notifier.Notify(recipientId, NotificationKind.AnnouncementPosted, target);
            }
        }

        activity.Record(ActivityAction.Created, announcement);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/announcements/{announcement.Id}",
            await AnnouncementResponse.LoadAsync(db, access, user, announcement, ct)
        );
    }
}
