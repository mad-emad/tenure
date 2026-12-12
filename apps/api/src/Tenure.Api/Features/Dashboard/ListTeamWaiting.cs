using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>
/// <c>GET /api/v1/team/waiting</c>: the direct reports' leave requests, attendance corrections and
/// expense requests in <c>Waiting</c>, oldest first (02-rules/dashboard-and-activity.md DASH-32).
/// Each item opens the request's own page, where its module decides it.
/// </summary>
public static class ListTeamWaiting
{
    /// <summary>
    /// One request; <see cref="EmploymentEndsOn"/> is the requester's end date while it waits
    /// (02-rules/people.md PPL-83).
    /// </summary>
    public sealed record Item(
        RequestSummary Request,
        PersonCard Employee,
        DateOnly? EmploymentEndsOn
    );

    // The team's waiting requests are few (a manager's direct reports), so they are merged across
    // the three modules in memory and sorted and paged there, with the same rules as a query.
    private sealed class Row
    {
        public required Guid Id { get; init; }
        public required DateTimeOffset SubmittedAt { get; init; }
        public required string Name { get; init; }
        public required Item Item { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("submittedAt")
    {
        ["submittedAt"] = r => r.SubmittedAt,
        ["name"] = r => r.Name,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListTeamWaiting))
            .WithDescription("`q` searches the person's name and the request's title.")
            .RequireAuthorization(Policies.HasDirectReports);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        Access access,
        CancellationToken ct
    )
    {
        var team = await access
            .Scope(db.Set<Employee>().AsNoTracking(), ListScope.Team, e => e.Id)
            .Select(e => new { e.Id, e.EndDate })
            .ToDictionaryAsync(e => e.Id, e => e.EndDate, ct);
        var waiting = await WaitingRequests.LoadAsync(
            db,
            team.Keys,
            WaitingRequests.ManagerKinds,
            ct
        );
        var cards = await DashboardPeople.CardsAsync(
            db,
            [.. waiting.Select(w => w.EmployeeId).Distinct()],
            ct
        );

        var q = paging.Q?.Trim();
        var rows = waiting
            .Select(w => new Row
            {
                Id = w.Request.Id,
                SubmittedAt = w.Request.SubmittedAt,
                Name = cards[w.EmployeeId].Name,
                Item = new Item(
                    w.Request,
                    cards[w.EmployeeId],
                    RequestNotes.EmploymentEndsOn(access, w.EmployeeId, true, team[w.EmployeeId])
                ),
            })
            .Where(r =>
                string.IsNullOrEmpty(q)
                || r.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                || r.Item.Request.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
            )
            .AsQueryable()
            .SortBy(paging.Sort, Sorts)
            .ToList();

        var offset = (long)(paging.PageNumber - 1) * paging.Size;
        var page =
            offset >= rows.Count
                ? []
                : rows.Skip((int)offset).Take(paging.Size).Select(r => r.Item).ToList();
        return TypedResults.Ok(
            new PagedResponse<Item>(page, rows.Count, paging.PageNumber, paging.Size)
        );
    }
}
