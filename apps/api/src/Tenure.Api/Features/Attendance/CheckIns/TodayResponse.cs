using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.AttendanceDays;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.CheckIns;

/// <summary>A person's state on their current work date (02-rules/attendance.md ATT-61, ATT-62).</summary>
public enum TodayState
{
    NotCheckedIn,
    CheckedIn,
    CheckedOut,
    OnLeave,
    Holiday,
    Weekend,

    /// <summary>Outside the employment or no shift in force: nothing to record.</summary>
    NotScheduled,
}

/// <summary>What the check-in button offers (ATT-61).</summary>
public enum NextAction
{
    CheckIn,
    CheckOut,

    /// <summary>No punch is possible: approved full-day leave, or not scheduled.</summary>
    None,
}

/// <summary>The current work date's punches, worked time and the next action.</summary>
public sealed record TodayResponse(
    DateOnly WorkDate,
    TodayState State,
    NextAction NextAction,
    int WorkedMinutes,
    HolidayLabel? Holiday,
    IReadOnlyList<PunchResponse> Punches
)
{
    public static TodayResponse For(
        AttendanceData data,
        Guid employeeId,
        DateOnly workDate,
        OrgClock clock
    )
    {
        var schedule = data.Schedule(employeeId);
        var punches = data.Punches(employeeId, workDate);
        var facts = punches.Select(p => new PunchFact(p.Kind, p.OccurredAt)).ToList();
        var holiday = schedule.HolidayOn(workDate);
        var label = holiday is null ? null : new HolidayLabel(holiday.Name, holiday.Multiplier);
        var shift = schedule.ShiftOn(workDate);
        var leave = data.Leave(employeeId, workDate);

        var (state, next) = (shift, punches.Count) switch
        {
            (null, _) => (TodayState.NotScheduled, NextAction.None),
            _ when !schedule.IsEmployedOn(workDate) => (TodayState.NotScheduled, NextAction.None),
            (_, > 0) when punches[^1].Kind == PunchKind.CheckIn => (
                TodayState.CheckedIn,
                NextAction.CheckOut
            ),
            (_, > 0) => (TodayState.CheckedOut, NextAction.CheckIn),
            _ when leave == LeavePortion.Full => (TodayState.OnLeave, NextAction.None),
            _ when holiday is not null => (TodayState.Holiday, NextAction.CheckIn),
            _ when leave != LeavePortion.None => (TodayState.OnLeave, NextAction.CheckIn),
            _ when !shift.WorksOn(workDate) => (TodayState.Weekend, NextAction.CheckIn),
            _ => (TodayState.NotCheckedIn, NextAction.CheckIn),
        };

        return new TodayResponse(
            workDate,
            state,
            next,
            AttendanceRules.WorkedMinutes(facts),
            label,
            [.. punches.Select(p => PunchResponse.From(p, clock))]
        );
    }
}
