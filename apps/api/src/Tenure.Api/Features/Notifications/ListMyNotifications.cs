using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Notifications;

/// <summary>
/// <c>GET /api/v1/me/notifications</c>: the signed-in person's notifications, newest first, 20 per
/// page by default, with optional <c>unread=true</c> filter and total <c>unreadCount</c> (NTF-20).
/// </summary>
public static class ListMyNotifications
{
    public sealed record Query
    {
        [Range(1, int.MaxValue)]
        public int? Page { get; init; }

        [Range(1, PagedRequest.MaxPageSize)]
        public int? PageSize { get; init; }

        /// <summary>When true, return only unread notifications.</summary>
        public bool? Unread { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListMyNotifications))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<NotificationsPageResponse>> Handle(
        [AsParameters] Query query,
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var mine = access.Scope(db.Set<Notification>().AsNoTracking(), ListScope.Me, n =>
            n.RecipientId
        );

        var unreadCount = await mine.CountAsync(n => n.ReadAt == null, ct);
        var filtered = query.Unread == true ? mine.Where(n => n.ReadAt == null) : mine;

        var paging = new PagedRequest
        {
            Page = query.Page,
            PageSize = query.PageSize ?? NotificationsRules.DefaultPageSize,
        };
        var page = await filtered
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .ToPagedResponseAsync(paging, ct);

        var items = await HydrateAsync(db, page.Items, ct);
        return TypedResults.Ok(
            new NotificationsPageResponse(items, page.Total, page.Page, page.PageSize, unreadCount)
        );
    }

    private static async Task<List<NotificationItem>> HydrateAsync(
        AppDbContext db,
        IReadOnlyList<Notification> rows,
        CancellationToken ct
    )
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var actorIds = rows.Where(n => n.ActorId.HasValue)
            .Select(n => n.ActorId!.Value)
            .Distinct()
            .ToList();

        var actors =
            actorIds.Count > 0
                ? await db.Set<Employee>()
                    .AsNoTracking()
                    .Where(e => actorIds.Contains(e.Id))
                    .Select(e => new
                    {
                        e.Id,
                        e.Name,
                        PictureFileId = db.Set<StoredFile>()
                            .Where(f =>
                                f.OwnerKind == FileOwnerKind.EmployeePicture && f.OwnerId == e.Id
                            )
                            .Select(f => (Guid?)f.Id)
                            .FirstOrDefault(),
                    })
                    .ToDictionaryAsync(e => e.Id, ct)
                : [];

        return
        [
            .. rows.Select(n =>
            {
                var actor =
                    n.ActorId is { } id && actors.TryGetValue(id, out var found) ? found : null;
                return new NotificationItem(
                    n.Id,
                    n.Type,
                    n.EntityType,
                    n.EntityId,
                    n.ActorId,
                    actor?.Name,
                    actor?.PictureFileId is { } pic ? $"/api/v1/files/{pic}" : null,
                    NotificationsRules.ParseDisplayValues(n.DisplayValues),
                    n.CreatedAt,
                    n.ReadAt
                );
            }),
        ];
    }
}
