using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.AttendanceDays;

namespace Tenure.Api.Features.Attendance.CheckIns;

/// <summary>
/// <c>GET /api/v1/me/attendance</c>: My attendance (02-rules/attendance.md ATT-61): today's state
/// and next action, the days of the range with their labels, the summary and the current shift.
/// The range defaults to the 30 days ending today and is clamped to the employment (ATT-60).
/// </summary>
public static class GetMyAttendance
{
    public sealed record Response(
        TodayResponse Today,
        DateOnly From,
        DateOnly To,
        IReadOnlyList<DayResponse> Days,
        AttendanceSummary Summary,
        CurrentShiftResponse? Shift
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetMyAttendance))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        DateOnly? from,
        DateOnly? to,
        AppDbContext db,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var view = await PersonAttendance.LoadAsync(db, clock, me, from, to, ct);
        return TypedResults.Ok(
            new Response(
                TodayResponse.For(view.Data, me, view.CurrentWorkDate, clock),
                view.Range.From,
                view.Range.To,
                view.Days,
                view.Summary,
                view.Shift
            )
        );
    }
}
