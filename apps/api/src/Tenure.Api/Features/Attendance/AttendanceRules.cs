using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>A day's label (02-rules/attendance.md ATT-24); computed when read, never stored.</summary>
public enum AttendanceStatus
{
    Present,
    HalfDay,
    Absent,

    /// <summary>The last punch is a check-in; shown as "Checked in" on the current work date (ATT-22).</summary>
    Incomplete,

    /// <summary>A working day without punches on or after the current work date (ATT-23).</summary>
    NotCheckedIn,
    Leave,
    HalfDayLeave,
    Holiday,
    Weekend,
}

/// <summary>How the half not on leave of a half-day leave date is judged (ATT-27).</summary>
public enum OtherHalf
{
    Worked,
    Absent,
    Incomplete,

    /// <summary>Not yet decided: the date is the current work date and nothing is open.</summary>
    Pending,
}

/// <summary>The approved leave on a date (ATT-20): none, both halves, or one half.</summary>
public enum LeavePortion
{
    None,
    Full,
    Morning,
    Afternoon,
}

/// <summary>One punch as the calculator sees it.</summary>
public sealed record PunchFact(PunchKind Kind, DateTimeOffset OccurredAt);

/// <summary>The holiday of a date for a person (SHF-33): its name and the winning multiplier.</summary>
public sealed record HolidayFact(Guid HolidayId, string Name, decimal Multiplier);

/// <summary>One holiday of a set linked to a shift, as the batch loader reads it.</summary>
public sealed record LinkedHoliday(
    Guid ShiftId,
    Guid HolidayId,
    DateOnly Date,
    string Name,
    decimal Multiplier,
    string SetName
);

/// <summary>A shift change of a person with its shift (SHF-20).</summary>
public sealed record ShiftPeriod(DateOnly StartsOn, Shift Shift);

/// <summary>What the day calculator decides for one date (ATT-20, ATT-26).</summary>
public sealed record DayResult(
    DateOnly Date,
    AttendanceStatus Status,
    int WorkedMinutes,
    decimal Expected,
    decimal Attended,
    bool IsCurrentWorkDate,
    DayHalf? LeaveHalf,
    OtherHalf? OtherHalf,
    HolidayFact? Holiday
);

/// <summary>The summary of a range (ATT-30 to ATT-32).</summary>
public sealed record AttendanceSummary(
    decimal? Percentage,
    decimal Expected,
    decimal Attended,
    int Present,
    int HalfDay,
    int Absent,
    int Incomplete,
    int Leave,
    int HalfDayLeave,
    int Holiday,
    int Weekend,
    int TotalWorkedMinutes,
    int AverageWorkedMinutes,
    int HolidaysWorked
)
{
    public static readonly AttendanceSummary Empty = new(
        null,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0
    );
}

/// <summary>Why "mark full day" skipped a person (ATT-42).</summary>
public enum FullDaySkipReason
{
    Self,
    OutsideEmployment,
    NoShift,
    Holiday,
    NotWorkingDay,
    Leave,
    NotOver,
    HasPunches,
}

/// <summary>A date range after clamping (ATT-60); empty when <see cref="From"/> is after <see cref="To"/>.</summary>
public sealed record DateRange(DateOnly From, DateOnly To)
{
    public bool IsEmpty => From > To;

    public IEnumerable<DateOnly> Dates()
    {
        for (var d = From; d <= To; d = d.AddDays(1))
        {
            yield return d;
        }
    }
}

/// <summary>
/// One person's working calendar: the employment window, the shift history and the holidays of
/// the linked sets. It answers the shift in force (SHF-21), the holiday (SHF-33) and the work date
/// of an instant (SHF-10), the three functions every module uses.
/// </summary>
public sealed class PersonSchedule
{
    private readonly List<ShiftPeriod> _periods;
    private readonly ILookup<(Guid ShiftId, DateOnly Date), LinkedHoliday> _holidays;

    public PersonSchedule(
        DateOnly joiningDate,
        DateOnly? endDate,
        IEnumerable<ShiftPeriod> periods,
        IEnumerable<LinkedHoliday> holidays
    )
    {
        JoiningDate = joiningDate;
        EndDate = endDate;
        _periods = [.. periods.OrderBy(p => p.StartsOn)];
        _holidays = holidays.ToLookup(h => (h.ShiftId, h.Date));
    }

    public DateOnly JoiningDate { get; }

    public DateOnly? EndDate { get; }

    public IReadOnlyList<ShiftPeriod> Periods => _periods;

    public bool IsEmployedOn(DateOnly date) =>
        date >= JoiningDate && (EndDate is not { } end || date <= end);

    /// <summary>SHF-21: the change with the latest date on or before the date; none after the end date.</summary>
    public Shift? ShiftOn(DateOnly date)
    {
        if (EndDate is { } end && date > end)
        {
            return null;
        }

        Shift? found = null;
        foreach (var period in _periods)
        {
            if (period.StartsOn > date)
            {
                break;
            }

            found = period.Shift;
        }

        return found;
    }

    /// <summary>SHF-33: the highest multiplier wins; on a tie, the set whose name sorts first.</summary>
    public HolidayFact? HolidayOn(DateOnly date)
    {
        if (ShiftOn(date) is not { } shift)
        {
            return null;
        }

        var winner = _holidays[(shift.Id, date)]
            .OrderByDescending(h => h.Multiplier)
            .ThenBy(h => h.SetName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(h => h.SetName, StringComparer.Ordinal)
            .FirstOrDefault();
        return winner is null
            ? null
            : new HolidayFact(winner.HolidayId, winner.Name, winner.Multiplier);
    }

    /// <summary>SHF-10: the start date of the closest duty period among D − 1, D and D + 1.</summary>
    public DateOnly WorkDate(DateTimeOffset instant, TimeZoneInfo zone)
    {
        var local = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
        DateOnly? best = null;
        var bestDistance = TimeSpan.MaxValue;
        foreach (var start in new[] { local.AddDays(-1), local, local.AddDays(1) })
        {
            if (ShiftOn(start) is not { } shift)
            {
                continue;
            }

            var (from, to) = AttendanceRules.DutyPeriod(shift, start, zone);
            var distance =
                instant < from ? from - instant
                : instant > to ? instant - to
                : TimeSpan.Zero;
            // Strictly closer only, so a tie keeps the earlier date.
            if (distance < bestDistance)
            {
                best = start;
                bestDistance = distance;
            }
        }

        return best ?? local;
    }
}

/// <summary>
/// The pure calculations of attendance and shifts (05-architecture.md API-09): duty periods,
/// worked time, the day calculator, the summary, the punch sequence check, range clamping and the
/// "mark full day" plan.
/// </summary>
public static class AttendanceRules
{
    public const int MaxRangeDays = 366;
    public const int DefaultRangeDays = 30;
    public const string AutoApprovalNote = "Approved automatically: no other approver";

    /// <summary>
    /// The UTC instant of a local date and time (SHF-11): a skipped time moves forward by the gap;
    /// a time that occurs twice takes the earlier occurrence.
    /// </summary>
    public static DateTimeOffset LocalInstant(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (zone.IsInvalidTime(local))
        {
            var gap =
                zone.GetUtcOffset(local.AddHours(12)) - zone.GetUtcOffset(local.AddHours(-12));
            local = local.Add(gap.Duration());
        }

        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset).ToUniversalTime();
    }

    /// <summary>SHF-02: the duty period of the instance of a shift that starts on a date.</summary>
    public static (DateTimeOffset From, DateTimeOffset To) DutyPeriod(
        Shift shift,
        DateOnly startsOn,
        TimeZoneInfo zone
    )
    {
        var from = LocalInstant(startsOn, shift.StartTime, zone);
        var endDate = shift.EndTime > shift.StartTime ? startsOn : startsOn.AddDays(1);
        return (from, LocalInstant(endDate, shift.EndTime, zone));
    }

    /// <summary>ATT-12: real elapsed time of the closed pairs, in whole minutes rounded down.</summary>
    public static int WorkedMinutes(IReadOnlyList<PunchFact> punches)
    {
        var ordered = punches.OrderBy(p => p.OccurredAt).ToList();
        long ticks = 0;
        for (var i = 0; i + 1 < ordered.Count; i++)
        {
            if (ordered[i].Kind == PunchKind.CheckIn && ordered[i + 1].Kind == PunchKind.CheckOut)
            {
                ticks += (ordered[i + 1].OccurredAt - ordered[i].OccurredAt).Ticks;
                i++;
            }
        }

        return (int)(ticks / TimeSpan.TicksPerMinute);
    }

    /// <summary>ATT-05: strictly increasing instants, starting with a check-in, alternating.</summary>
    public static bool IsValidSequence(IReadOnlyList<PunchFact> punches)
    {
        var ordered = punches.OrderBy(p => p.OccurredAt).ToList();
        for (var i = 0; i < ordered.Count; i++)
        {
            var expected = i % 2 == 0 ? PunchKind.CheckIn : PunchKind.CheckOut;
            if (ordered[i].Kind != expected)
            {
                return false;
            }

            if (i > 0 && ordered[i].OccurredAt <= ordered[i - 1].OccurredAt)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The approved leave on a date from its approved halves (ATT-24 step 2).</summary>
    public static LeavePortion Portion(IEnumerable<DayHalf> approvedHalves)
    {
        var halves = approvedHalves.ToHashSet();
        return (halves.Contains(DayHalf.Morning), halves.Contains(DayHalf.Afternoon)) switch
        {
            (true, true) => LeavePortion.Full,
            (true, false) => LeavePortion.Morning,
            (false, true) => LeavePortion.Afternoon,
            _ => LeavePortion.None,
        };
    }

    /// <summary>
    /// The day calculator (ATT-20 to ATT-27). Null means the date is not part of the person's
    /// attendance (outside employment, or no shift in force).
    /// </summary>
    public static DayResult? Day(
        DateOnly date,
        IReadOnlyList<PunchFact> punches,
        Shift? shift,
        HolidayFact? holiday,
        LeavePortion leave,
        bool employed,
        DateOnly currentWorkDate
    )
    {
        if (!employed || shift is null)
        {
            return null;
        }

        var worked = WorkedMinutes(punches);
        var open = punches.Count > 0 && punches.MaxBy(p => p.OccurredAt)!.Kind == PunchKind.CheckIn;
        var past = date < currentWorkDate;
        var label =
            holiday is not null ? new Label(AttendanceStatus.Holiday, 0, 0)
            : leave == LeavePortion.Full ? new Label(AttendanceStatus.Leave, 0, 0)
            : leave != LeavePortion.None ? HalfDayLeave(leave, worked, open, past, shift)
            : !shift.WorksOn(date) ? new Label(AttendanceStatus.Weekend, 0, 0)
            : WorkingDay(punches.Count, worked, open, past, shift);
        return new DayResult(
            date,
            label.Status,
            worked,
            label.Expected,
            label.Attended,
            date == currentWorkDate,
            label.Half,
            label.Other,
            holiday
        );
    }

    // ATT-27: the half not on leave is worked, absent once past, or open.
    private static Label HalfDayLeave(
        LeavePortion leave,
        int worked,
        bool open,
        bool past,
        Shift shift
    )
    {
        var half = leave == LeavePortion.Morning ? DayHalf.Morning : DayHalf.Afternoon;
        return open ? new Label(AttendanceStatus.HalfDayLeave, 0, 0, half, OtherHalf.Incomplete)
            : worked + shift.ShortfallAllowanceMinutes >= shift.HalfDayMinutes
                ? new Label(AttendanceStatus.HalfDayLeave, 0.5m, 0.5m, half, OtherHalf.Worked)
            : past ? new Label(AttendanceStatus.HalfDayLeave, 0.5m, 0, half, OtherHalf.Absent)
            : new Label(AttendanceStatus.HalfDayLeave, 0, 0, half, OtherHalf.Pending);
    }

    // ATT-21 to ATT-23 on a working day without leave.
    private static Label WorkingDay(int punchCount, int worked, bool open, bool past, Shift shift)
    {
        if (punchCount == 0)
        {
            return past
                ? new Label(AttendanceStatus.Absent, 1, 0)
                : new Label(AttendanceStatus.NotCheckedIn, 0, 0);
        }

        var credited = worked + shift.ShortfallAllowanceMinutes;
        return open ? new Label(AttendanceStatus.Incomplete, 0, 0)
            : credited >= shift.FullDayMinutes ? new Label(AttendanceStatus.Present, 1, 1)
            : credited >= shift.HalfDayMinutes ? new Label(AttendanceStatus.HalfDay, 1, 0.5m)
            : new Label(AttendanceStatus.Absent, 1, 0);
    }

    private sealed record Label(
        AttendanceStatus Status,
        decimal Expected,
        decimal Attended,
        DayHalf? Half = null,
        OtherHalf? Other = null
    );

    /// <summary>ATT-30 to ATT-32 over the days before the current work date.</summary>
    public static AttendanceSummary Summarize(IEnumerable<DayResult> days, DateOnly currentWorkDate)
    {
        var counted = days.Where(d => d.Date < currentWorkDate).ToList();
        if (counted.Count == 0)
        {
            return AttendanceSummary.Empty;
        }

        var expected = counted.Sum(d => d.Expected);
        var attended = counted.Sum(d => d.Attended);
        var total = counted.Sum(d => d.WorkedMinutes);
        var workedDays = counted.Count(d => d.WorkedMinutes > 0);
        int Count(AttendanceStatus status) => counted.Count(d => d.Status == status);

        return new AttendanceSummary(
            Percentage(attended, expected),
            expected,
            attended,
            Count(AttendanceStatus.Present),
            Count(AttendanceStatus.HalfDay),
            Count(AttendanceStatus.Absent),
            Count(AttendanceStatus.Incomplete),
            Count(AttendanceStatus.Leave),
            Count(AttendanceStatus.HalfDayLeave),
            Count(AttendanceStatus.Holiday),
            Count(AttendanceStatus.Weekend),
            total,
            workedDays == 0 ? 0 : total / workedDays,
            counted.Count(d => d.Status == AttendanceStatus.Holiday && d.WorkedMinutes > 0)
        );
    }

    /// <summary>ATT-31: one decimal, half away from zero; none when nothing was expected.</summary>
    public static decimal? Percentage(decimal attended, decimal expected) =>
        expected == 0
            ? null
            : Math.Round(attended / expected * 100m, 1, MidpointRounding.AwayFromZero);

    /// <summary>
    /// ATT-60: the requested range, defaulting to the 30 days ending today; longer than 366 days or
    /// reversed is 400. The result is clamped to the employment and to today.
    /// </summary>
    public static DateRange ClampRange(
        DateOnly? from,
        DateOnly? to,
        DateOnly joiningDate,
        DateOnly? endDate,
        DateOnly today
    )
    {
        var requested = Requested(from, to, today);
        var start = requested.From > joiningDate ? requested.From : joiningDate;
        var stop = requested.To;
        if (endDate is { } end && end < stop)
        {
            stop = end;
        }

        if (today < stop)
        {
            stop = today;
        }

        return new DateRange(start, stop);
    }

    /// <summary>The requested range before clamping to a person (ATT-60), checked for its length.</summary>
    public static DateRange Requested(DateOnly? from, DateOnly? to, DateOnly today)
    {
        var end = to ?? today;
        var start = from ?? end.AddDays(-(DefaultRangeDays - 1));
        if (start > end)
        {
            throw new InvalidRequestException("from", "The start must not be after the end.");
        }

        if (end.DayNumber - start.DayNumber + 1 > MaxRangeDays)
        {
            throw new InvalidRequestException("to", $"A range covers at most {MaxRangeDays} days.");
        }

        return new DateRange(start, end);
    }

    private static FullDaySkipReason? Ineligible(
        DateOnly date,
        bool isSelf,
        PersonSchedule schedule,
        LeavePortion leave
    ) =>
        isSelf ? FullDaySkipReason.Self
        : !schedule.IsEmployedOn(date) ? FullDaySkipReason.OutsideEmployment
        : schedule.ShiftOn(date) is not { } shift ? FullDaySkipReason.NoShift
        : schedule.HolidayOn(date) is not null ? FullDaySkipReason.Holiday
        : !shift.WorksOn(date) ? FullDaySkipReason.NotWorkingDay
        : leave != LeavePortion.None ? FullDaySkipReason.Leave
        : null;

    /// <summary>
    /// ATT-42: why a person is skipped, or null with the two punches to write. The checks run in
    /// the order the requirement lists them.
    /// </summary>
    public static (
        FullDaySkipReason? Skip,
        DateTimeOffset CheckIn,
        DateTimeOffset CheckOut
    ) PlanFullDay(
        DateOnly date,
        bool isSelf,
        PersonSchedule schedule,
        LeavePortion leave,
        bool hasPunches,
        bool replaceExisting,
        DateTimeOffset now,
        TimeZoneInfo zone
    )
    {
        if (Ineligible(date, isSelf, schedule, leave) is { } reason)
        {
            return (reason, default, default);
        }

        var shift = schedule.ShiftOn(date)!;
        var checkIn = LocalInstant(date, shift.StartTime, zone);
        var checkOut = checkIn.AddMinutes(shift.FullDayMinutes);
        if (checkOut > now)
        {
            return (FullDaySkipReason.NotOver, default, default);
        }

        if (hasPunches && !replaceExisting)
        {
            return (FullDaySkipReason.HasPunches, default, default);
        }

        return (null, checkIn, checkOut);
    }
}
