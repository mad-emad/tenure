using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Activity;

/// <summary>
/// <c>GET /api/v1/activity</c>: read-only Admin audit trail, newest first, 50 per page by default,
/// filterable by entity type, entity ID, action, actor and organization-local date range, searchable
/// by entity label, and filtering compensation events for Admins without compensation permission
/// (ACT-07, ACT-08, SEC-84).
/// </summary>
public static class ListActivity
{
    public sealed record Query
    {
        [Range(1, int.MaxValue)]
        public int? Page { get; init; }

        [Range(1, PagedRequest.MaxPageSize)]
        public int? PageSize { get; init; }

        [StringLength(64)]
        public string? Sort
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(PagedRequest.MaxSearchLength)]
        public string? Q
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [StringLength(AuditEvent.EntityTypeMaxLength)]
        public string? EntityType
        {
            get;
            init => field = TextInput.Clean(value);
        }

        public Guid? EntityId { get; init; }

        [StringLength(AuditEvent.ActionMaxLength)]
        public string? Action
        {
            get;
            init => field = TextInput.Clean(value);
        }

        /// <summary>Filter by acting employee ID (named <c>actor</c> per SEC-83).</summary>
        public Guid? Actor { get; init; }

        /// <summary>Inclusive start date in the organization's time zone (ACT-07, X-06).</summary>
        public DateOnly? From { get; init; }

        /// <summary>Inclusive end date in the organization's time zone (ACT-07, X-06).</summary>
        public DateOnly? To { get; init; }
    }

    public sealed record Item(
        Guid Id,
        DateTimeOffset OccurredAt,
        Guid? ActorId,
        string ActorName,
        string Action,
        string EntityType,
        Guid EntityId,
        string EntityLabel,
        IReadOnlyList<AuditChangeItem> Changes,
        string Note
    );

    private static readonly SortKeys<AuditEvent> Sorts = new("-occurredAt")
    {
        ["occurredAt"] = e => e.OccurredAt,
        ["action"] = e => e.Action,
        ["entityType"] = e => e.EntityType,
        ["actorName"] = e => e.ActorName,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListActivity))
            .WithDescription(
                "`q` searches the entity label. Sort by `occurredAt`, `action`, `entityType`, or `actorName` (default `-occurredAt`)."
            )
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] Query query,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        if (query.From is { } f && query.To is { } t && t < f)
        {
            throw new InvalidRequestException("to", "End date cannot be before start date.");
        }

        var canSeeCompensation = access.CanViewPayOf(Guid.Empty);
        var events = ApplyFilters(
            db.Set<AuditEvent>().AsNoTracking(),
            query,
            canSeeCompensation,
            clock
        );
        var paging = new PagedRequest
        {
            Page = query.Page,
            PageSize = query.PageSize ?? ActivityRules.DefaultPageSize,
            Sort = query.Sort,
            Q = query.Q,
        };

        var page = await events
            .WhereSearch(query.Q, e => e.EntityLabel)
            .SortBy(query.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        var items = page
            .Items.Select(e => new Item(
                e.Id,
                e.OccurredAt,
                e.ActorId,
                e.ActorName,
                e.Action,
                e.EntityType,
                e.EntityId,
                e.EntityLabel,
                ActivityRules.ParseChanges(e.Changes, canSeeCompensation),
                e.Note
            ))
            .ToList();

        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }

    private static IQueryable<AuditEvent> ApplyFilters(
        IQueryable<AuditEvent> query,
        Query filters,
        bool canSeeCompensation,
        OrgClock clock
    )
    {
        if (!canSeeCompensation)
        {
            query = query.Where(e =>
                !ActivityRules.CompensationActions.Contains(e.Action)
                && !ActivityRules.CompensationEntityTypes.Contains(e.EntityType)
            );
        }

        if (!string.IsNullOrEmpty(filters.EntityType))
        {
            query = query.Where(e => e.EntityType == filters.EntityType);
        }

        if (filters.EntityId is { } entityId)
        {
            query = query.Where(e => e.EntityId == entityId);
        }

        if (!string.IsNullOrEmpty(filters.Action))
        {
            query = query.Where(e => e.Action == filters.Action);
        }

        if (filters.Actor is { } actor)
        {
            query = query.Where(e => e.ActorId == actor);
        }

        if (filters.From is { } from)
        {
            var start = clock.ToInstant(from, TimeOnly.MinValue);
            query = query.Where(e => e.OccurredAt >= start);
        }

        if (filters.To is { } to)
        {
            var exclusiveEnd = clock.ToInstant(to.AddDays(1), TimeOnly.MinValue);
            query = query.Where(e => e.OccurredAt < exclusiveEnd);
        }

        return query;
    }
}
