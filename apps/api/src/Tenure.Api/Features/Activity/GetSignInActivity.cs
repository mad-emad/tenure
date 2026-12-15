using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Activity;

/// <summary>
/// <c>GET /api/v1/sign-in-activity</c>: 7-day daily sign-in counts in the organization's time zone
/// (DASH-16, SEC-86). Counts sign-ins, not distinct people, beside the people absent each day and whether the day
/// was a Holiday or a Weekend.
/// </summary>
public static class GetSignInActivity
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetSignInActivity))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<SignInActivityResponse>> Handle(
        AppDbContext db,
        OrgClock clock,
        IDailyAttendance attendance,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var firstDay = today.AddDays(-(ActivityRules.SignInWindowDays - 1));
        var start = clock.ToInstant(firstDay, TimeOnly.MinValue);
        var exclusiveEnd = clock.ToInstant(today.AddDays(1), TimeOnly.MinValue);

        var instants = await db.Set<SignInEvent>()
            .AsNoTracking()
            .Where(s => s.OccurredAt >= start && s.OccurredAt < exclusiveEnd)
            .Select(s => s.OccurredAt)
            .ToListAsync(ct);

        var days = await attendance.PerDayAsync(firstDay, today, ct);

        return TypedResults.Ok(
            ActivityRules.SummarizeSignIns(instants, today, clock.ToLocalDate, days)
        );
    }
}
