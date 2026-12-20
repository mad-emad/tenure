namespace Tenure.Api.Common.Contracts;

/// <summary>Why a whole day was off for the organization (DASH-16).</summary>
public enum DayOff
{
    Holiday,
    Weekend,
}

/// <summary>
/// One day of the organization's attendance: how many people were absent (ATT-30's Absent
/// status), and whether it was a day off, a Holiday or a Weekend for most people employed on it.
/// </summary>
public sealed record OrgDay(int Absent, DayOff? DayOff);

/// <summary>
/// The organization's attendance per day of a range, owned by Attendance and read by the sign-in
/// activity card (DASH-16), which may not reach into another module's types (API-07).
/// </summary>
public interface IDailyAttendance
{
#pragma warning disable CA1716 // "from" and "to" name the range as IWorkCalendar does (05-architecture.md §3.4)
    public Task<IReadOnlyDictionary<DateOnly, OrgDay>> PerDayAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    );
#pragma warning restore CA1716
}
