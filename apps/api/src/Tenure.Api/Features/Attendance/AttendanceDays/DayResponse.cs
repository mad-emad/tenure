using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>One punch with its local date and time in the organization's zone.</summary>
public sealed record PunchResponse(
    Guid Id,
    PunchKind Kind,
    DateTimeOffset OccurredAt,
    DateOnly LocalDate,
    TimeOnly LocalTime,
    PunchSource Source
)
{
    public static PunchResponse From(LoadedPunch p, OrgClock clock)
    {
        var local = clock.ToLocal(p.OccurredAt);
        return new(
            p.Id,
            p.Kind,
            p.OccurredAt,
            DateOnly.FromDateTime(local),
            TimeOnly.FromDateTime(local),
            p.Source
        );
    }
}

/// <summary>The holiday of a date and its multiplier, shown beside hours worked (ATT-25).</summary>
public sealed record HolidayLabel(string Name, decimal Multiplier);

/// <summary>
/// One date of a person's attendance as the day calculator labels it (ATT-20 to ATT-27). The
/// status is never supplied by a client.
/// </summary>
public sealed record DayResponse(
    DateOnly Date,
    AttendanceStatus Status,
    int WorkedMinutes,
    bool IsCurrentWorkDate,
    DayHalf? LeaveHalf,
    OtherHalf? OtherHalf,
    HolidayLabel? Holiday,
    IReadOnlyList<PunchResponse> Punches
)
{
    public static DayResponse From(
        DayResult day,
        IEnumerable<LoadedPunch> punches,
        OrgClock clock
    ) =>
        new(
            day.Date,
            day.Status,
            day.WorkedMinutes,
            day.IsCurrentWorkDate,
            day.LeaveHalf,
            day.OtherHalf,
            day.Holiday is { } h ? new HolidayLabel(h.Name, h.Multiplier) : null,
            [.. punches.Select(p => PunchResponse.From(p, clock))]
        );

    /// <summary>The days of a range, newest first.</summary>
    public static IReadOnlyList<DayResponse> List(
        AttendanceData data,
        Guid employeeId,
        IEnumerable<DayResult> days,
        OrgClock clock
    ) =>
        [
            .. days.OrderByDescending(d => d.Date)
                .Select(d => From(d, data.Punches(employeeId, d.Date), clock)),
        ];
}

/// <summary>A person's shift as it is now (SHF-07): times, thresholds and working days.</summary>
public sealed record CurrentShiftResponse(
    Guid Id,
    string Name,
    TagColor Color,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int FullDayMinutes,
    int HalfDayMinutes,
    int ShortfallAllowanceMinutes,
    IReadOnlyList<DayOfWeek> WorkingDays,
    DateOnly Since
)
{
    /// <summary>The shift in force today, or null before the first change or after the end date.</summary>
    public static CurrentShiftResponse? For(PersonSchedule schedule, DateOnly today)
    {
        if (schedule.ShiftOn(today) is not { } shift)
        {
            return null;
        }

        var since = schedule.Periods.Last(p => p.StartsOn <= today).StartsOn;
        return new(
            shift.Id,
            shift.Name,
            shift.Color,
            shift.StartTime,
            shift.EndTime,
            shift.FullDayMinutes,
            shift.HalfDayMinutes,
            shift.ShortfallAllowanceMinutes,
            [.. shift.WorkingDays.Select(d => (DayOfWeek)d)],
            since
        );
    }
}
