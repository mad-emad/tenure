using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.AttendanceDays;
using Tenure.Api.Features.Attendance.ShiftAssignments;

namespace Tenure.Api.Features.Attendance.CheckIns;

/// <summary>
/// <c>GET /api/v1/me/attendance/shift</c>: the caller's current shift, shift history and the
/// holidays that apply to them this year and next, from their shift history
/// (02-rules/shifts-and-holidays.md SHF-07, SHF-26, SHF-35).
/// </summary>
public static class GetMyShift
{
    public sealed record HolidayItem(DateOnly Date, string Name, decimal Multiplier);

    public sealed record Response(
        CurrentShiftResponse? Current,
        IReadOnlyList<ShiftPeriodResponse> History,
        IReadOnlyList<HolidayItem> Holidays
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/shift", Handle)
            .WithName(nameof(GetMyShift))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        AppDbContext db,
        CurrentUser user,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var me = user.EmployeeId;
        var today = clock.Today;
        var from = new DateOnly(today.Year, 1, 1);
        var to = new DateOnly(today.Year + 1, 12, 31);
        var window = await AttendanceWrites.WindowAsync(db, me, ct);
        var data = await AttendanceData.LoadAsync(db, window, from, to, ct);
        var schedule = data.Schedule(me);
        var holidays = new DateRange(from, to)
            .Dates()
            .Select(d => (Date: d, Holiday: schedule.HolidayOn(d)))
            .Where(x => x.Holiday is not null)
            .Select(x => new HolidayItem(x.Date, x.Holiday!.Name, x.Holiday.Multiplier))
            .ToList();

        return TypedResults.Ok(
            new Response(
                CurrentShiftResponse.For(schedule, today),
                await ShiftHistory.LoadAsync(db, me, today, ct),
                holidays
            )
        );
    }
}
