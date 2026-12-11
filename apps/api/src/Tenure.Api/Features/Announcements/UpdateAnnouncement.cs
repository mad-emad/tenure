using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Announcements.Domain;

namespace Tenure.Api.Features.Announcements;

/// <summary>
/// <c>PUT /api/v1/announcements/{id}</c>: only the author edits their announcement (even if no
/// longer Admin); notifies only newly mentioned people (ANN-06, ANN-07, ANN-20, ANN-21).
/// </summary>
public static class UpdateAnnouncement
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateAnnouncement))
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<AnnouncementResponse>> Handle(
        Guid id,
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
        var announcement = await db.RequireAsync<Announcement>(id, ct);
        if (!access.IsSelf(announcement.AuthorId))
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var scope = request.AudienceScope!.Value;
        var audienceIds = await AnnouncementAccess.ResolveAudienceAsync(
            db,
            scope,
            request.AudienceIds,
            ct
        );

        var changes = new List<FieldChange>();
        if (!string.Equals(announcement.Title, request.Title, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("title", announcement.Title, request.Title));
        }

        if (!string.Equals(announcement.Body, request.Body, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("body", announcement.Body, request.Body));
        }

        if (
            announcement.AudienceScope != scope
            || !announcement.AudienceIds.SequenceEqual(audienceIds)
        )
        {
            changes.Add(
                new FieldChange("audience", announcement.AudienceScope.ToString(), scope.ToString())
            );
        }

        announcement.Change(request.Title, request.Body, scope, audienceIds);
        await AnnouncementAccess.SyncAnnouncementMentionsAsync(
            db,
            access,
            clock,
            notifier,
            announcement,
            ct
        );

        // Even when fields match, force UpdatedAt/UpdatedBy so an explicit save stamps edit metadata.
        db.Entry(announcement).Property(a => a.Title).IsModified = true;
        activity.Record(
            ActivityAction.Updated,
            announcement,
            changes.Count > 0 ? new ActivityDetails(changes) : null
        );
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(
            await AnnouncementResponse.LoadAsync(db, access, user, announcement, ct)
        );
    }
}
