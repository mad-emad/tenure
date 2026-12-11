using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>One historical resignation shown on the signed-in person's Resignation page.</summary>
public sealed record MyExitHistoryItem(
    Guid Id,
    DateOnly LastWorkingDate,
    string Reason,
    ExitRequestStatus Status,
    DateTimeOffset? DecidedAt,
    string DecisionNote,
    DateTimeOffset CreatedAt
);

/// <summary>
/// The signed-in person's Resignation view (EXIT-30): only their own resignations, never a
/// termination about them.
/// </summary>
public sealed record MyExitResponse(
    ExitDetailResponse? Current,
    IReadOnlyList<MyExitHistoryItem> History,
    bool CanFileResignation,
    DateOnly? EmploymentEndDate
);

/// <summary>
/// <c>GET /api/v1/me/exit</c>: returns the caller's own waiting resignation and resignation
/// history; terminations about the caller are never exposed (EXIT-30).
/// </summary>
public static class GetMyExit
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetMyExit))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<MyExitResponse>> Handle(
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var endDate = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == user.EmployeeId)
            .Select(e => e.EndDate)
            .SingleAsync(ct);

        var resignations = await db.Set<ExitRequest>()
            .AsNoTracking()
            .Where(e => e.EmployeeId == user.EmployeeId && e.Kind == ExitKind.Resignation)
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .ToListAsync(ct);

        var waiting = resignations.FirstOrDefault(e => e.Status == ExitRequestStatus.Waiting);
        var current = waiting is null
            ? null
            : await ExitDetailResponse.BuildAsync(db, access, waiting, today, ct);
        var history = resignations
            .Where(e => e.Status != ExitRequestStatus.Waiting)
            .Select(e => new MyExitHistoryItem(
                e.Id,
                e.LastWorkingDate,
                e.Reason,
                e.Status,
                e.DecidedAt,
                e.DecisionNote,
                e.CreatedAt
            ))
            .ToList();

        // Never reveals whether a hidden Waiting termination exists (EXIT-30).
        var canFile = endDate is null && waiting is null;
        return TypedResults.Ok(new MyExitResponse(current, history, canFile, endDate));
    }
}
