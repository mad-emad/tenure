using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>A birthday or a work anniversary on the employee home (DASH-26).</summary>
public enum CelebrationKind
{
    Birthday,
    WorkAnniversary,
}

/// <summary>
/// <c>GET /api/v1/me/home</c>: what the employee home needs that no module serves (DASH-22,
/// DASH-25, DASH-26). Today's check-in, balances, announcements and holidays come from their
/// modules' own endpoints.
/// </summary>
public static class GetMyHome
{
    /// <summary>
    /// A colleague's occasion as day and month only: never a year, an age or a number of years
    /// (DASH-26, AUTHZ-33, D66).
    /// </summary>
    public sealed record Celebration(
        Guid EmployeeId,
        string Name,
        string? PictureUrl,
        CelebrationKind Kind,
        int Month,
        int Day
    );

    public sealed record RequestCount(RequestKind Kind, int Count);

    /// <summary>
    /// <see cref="WaitingForYou"/> is null for a person with no direct reports;
    /// <see cref="FeedbackRequests"/> counts the candidate tasks waiting for the caller's feedback.
    /// <see cref="Today"/> is the organization's date, so the page's other cards (holidays, who
    /// is away) count from the same day as the API.
    /// </summary>
    public sealed record Response(
        DateOnly Today,
        IReadOnlyList<RequestSummary> MyRequests,
        int MyRequestsTotal,
        IReadOnlyList<RequestCount> MyRequestCounts,
        int? WaitingForYou,
        int FeedbackRequests,
        IReadOnlyList<Celebration> Celebrations
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetMyHome))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        AppDbContext db,
        CurrentUser user,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var today = clock.Today;

        var mine = await WaitingRequests.LoadAsync(db, [me], WaitingRequests.AllKinds, ct);
        var latest = mine.Select(r => r.Request)
            .OrderByDescending(r => r.SubmittedAt)
            .ThenByDescending(r => r.Id)
            .Take(DashboardRules.LatestRequests)
            .ToList();
        var counts = mine.GroupBy(r => r.Request.Kind)
            .OrderBy(g => g.Key)
            .Select(g => new RequestCount(g.Key, g.Count()))
            .ToList();

        int? waitingForYou = null;
        if (await access.HasDirectReportsAsync(ct))
        {
            var team = await TeamIdsAsync(db, access, ct);
            waitingForYou = (
                await WaitingRequests.LoadAsync(db, team, WaitingRequests.ManagerKinds, ct)
            ).Count;
        }

        var feedback = await db.Set<CandidateTask>()
            .CountAsync(
                t =>
                    t.FeedbackProviderId == me
                    && t.Status != CandidateTaskStatus.Passed
                    && t.Status != CandidateTaskStatus.Failed,
                ct
            );

        return TypedResults.Ok(
            new Response(
                today,
                latest,
                mine.Count,
                counts,
                waitingForYou,
                feedback,
                await CelebrationsAsync(db, today, ct)
            )
        );
    }

    internal static Task<List<Guid>> TeamIdsAsync(
        AppDbContext db,
        Access access,
        CancellationToken ct
    ) =>
        access
            .Scope(db.Set<Employee>().AsNoTracking(), ListScope.Team, e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(ct);

    private static async Task<List<Celebration>> CelebrationsAsync(
        AppDbContext db,
        DateOnly today,
        CancellationToken ct
    )
    {
        var dates = DashboardRules.CelebrationDates(today);
        var people = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.EndDate == null || e.EndDate >= today)
            .Select(e => new
            {
                e.Id,
                e.DateOfBirth,
                e.JoiningDate,
            })
            .ToListAsync(ct);

        List<(Guid Id, CelebrationKind Kind, DateOnly On)> found = [];
        foreach (var person in people)
        {
            if (
                person.DateOfBirth is { } birth
                && DashboardRules.MatchingDate(birth, dates) is { } birthday
            )
            {
                found.Add((person.Id, CelebrationKind.Birthday, birthday));
            }

            if (
                DashboardRules.MatchingDate(person.JoiningDate, dates) is { } anniversary
                && DashboardRules.AnniversaryYears(person.JoiningDate, anniversary) is not null
            )
            {
                found.Add((person.Id, CelebrationKind.WorkAnniversary, anniversary));
            }
        }

        var cards = await DashboardPeople.CardsAsync(
            db,
            [.. found.Select(f => f.Id).Distinct()],
            ct
        );
        return
        [
            .. found
                .OrderBy(f => f.On)
                .ThenBy(f => cards[f.Id].Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(f => f.Kind)
                .Select(f => new Celebration(
                    f.Id,
                    cards[f.Id].Name,
                    cards[f.Id].PictureUrl,
                    f.Kind,
                    f.On.Month,
                    f.On.Day
                )),
        ];
    }
}
