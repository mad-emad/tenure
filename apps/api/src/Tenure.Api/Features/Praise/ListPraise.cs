using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Features.Praise.Domain;

namespace Tenure.Api.Features.Praise;

/// <summary>
/// <c>GET /api/v1/praise</c>: public praise feed for the organization or for one person's profile,
/// newest first, 10 per page by default (PRS-03, PRS-07).
/// </summary>
public static class ListPraise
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

        public Guid? RecipientId { get; init; }
        public Guid? GiverId { get; init; }
        public PraiseBadge? Badge { get; init; }
    }

    private sealed class Row
    {
        public Guid Id { get; init; }
        public Domain.Praise Praise { get; init; } = null!;
        public string Message { get; init; } = "";
        public DateTimeOffset CreatedAt { get; init; }
        public string GiverName { get; init; } = "";
        public string RecipientName { get; init; } = "";
    }

    private static readonly SortKeys<Row> Sorts = new("-createdAt")
    {
        ["createdAt"] = r => r.CreatedAt,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListPraise))
            .WithDescription(
                "`q` searches the message, giver name and recipient name. Sort by `createdAt` (default `-createdAt`)."
            )
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<PagedResponse<PraiseItem>>> Handle(
        [AsParameters] Query query,
        AppDbContext db,
        Access access,
        CurrentUser user,
        CancellationToken ct
    )
    {
        var paging = new PagedRequest
        {
            Page = query.Page,
            PageSize = query.PageSize ?? PraiseRules.DefaultPageSize,
            Sort = query.Sort,
            Q = query.Q,
        };

        var praises = db.Set<Domain.Praise>().AsNoTracking();
        if (query.RecipientId is { } recipientId)
        {
            praises = praises.Where(p => p.RecipientId == recipientId);
        }

        if (query.GiverId is { } giverId)
        {
            praises = praises.Where(p => p.GiverId == giverId);
        }

        if (query.Badge is { } badge)
        {
            praises = praises.Where(p => p.Badge == badge);
        }

        var joined =
            from p in praises
            join g in db.Set<Employee>().AsNoTracking() on p.GiverId equals g.Id
            join r in db.Set<Employee>().AsNoTracking() on p.RecipientId equals r.Id
            select new Row
            {
                Id = p.Id,
                Praise = p,
                Message = p.Message,
                CreatedAt = p.CreatedAt,
                GiverName = g.Name,
                RecipientName = r.Name,
            };

        var page = await joined
            .WhereSearch(query.Q, x => x.Message, x => x.GiverName, x => x.RecipientName)
            .SortBy(query.Sort, Sorts)
            .Select(x => x.Praise)
            .ToPagedResponseAsync(paging, ct);

        var items = await PraiseItem.HydrateAsync(
            db,
            page.Items,
            user.EmployeeId,
            access.IsAdmin,
            ct
        );
        return TypedResults.Ok(
            new PagedResponse<PraiseItem>(items, page.Total, page.Page, page.PageSize)
        );
    }
}
