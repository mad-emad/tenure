using Tenure.Api.Common.Contracts;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>How an employee stands toward their account (02-rules/dashboard-and-activity.md DASH-10).</summary>
public enum Registration
{
    /// <summary>The account was activated; its access may be Active or Suspended.</summary>
    Registered,

    /// <summary>Still invited, with an unexpired invitation link.</summary>
    YetToRegister,

    /// <summary>Still invited, with no unexpired invitation link (never sent, expired or cancelled).</summary>
    NotInvited,
}

/// <summary>A direct report's label for today on My team (DASH-31).</summary>
public enum TeamDayStatus
{
    Holiday,
    OnLeave,
    HalfDayLeave,
    Weekend,
    CheckedIn,
    CheckedOut,
    NotCheckedIn,
}

/// <summary>
/// Today's label of one direct report. For <see cref="TeamDayStatus.HalfDayLeave"/>,
/// <see cref="LeaveHalf"/> is the half on leave and <see cref="OtherHalf"/> the attendance of the
/// other half; both are null otherwise.
/// </summary>
public sealed record TeamDay(TeamDayStatus Status, DayHalf? LeaveHalf, TeamDayStatus? OtherHalf);

/// <summary>
/// Pure rules of the dashboard, the employee home and My team (02-rules/dashboard-and-activity.md
/// DASH-10 to DASH-35). Dates are organization-local; the callers pass today.
/// </summary>
public static class DashboardRules
{
    /// <summary>The new hires and leaving window, on each side of today (DASH-12, DASH-13).</summary>
    public const int DashboardWindowDays = 14;

    /// <summary>The birthdays and work anniversaries window, on each side of today (DASH-14).</summary>
    public const int CelebrationWindowDays = 7;

    /// <summary>A direct report shows "Leaving on &lt;date&gt;" this many days ahead (DASH-31).</summary>
    public const int LeavingNoticeDays = 30;

    /// <summary>The home's "My requests" card lists this many (DASH-22).</summary>
    public const int LatestRequests = 5;

    /// <summary>Who is away on My team covers today and the next six days (DASH-33).</summary>
    public const int AwayDays = 7;

    /// <summary>Whether <paramref name="date"/> lies within <paramref name="days"/> of today, both ends included (X-07).</summary>
    public static bool IsWithinWindow(DateOnly date, DateOnly today, int days) =>
        date >= today.AddDays(-days) && date <= today.AddDays(days);

    /// <summary>The 15 calendar dates from today − 7 to today + 7 (DASH-14).</summary>
    public static IReadOnlyList<DateOnly> CelebrationDates(DateOnly today) =>
        [
            .. Enumerable
                .Range(-CelebrationWindowDays, (2 * CelebrationWindowDays) + 1)
                .Select(today.AddDays),
        ];

    /// <summary>
    /// The date of <paramref name="dates"/> whose month and day equal those of
    /// <paramref name="annual"/> (a birth or joining date), or null. 29 February matches
    /// 28 February in a year that is not a leap year (DASH-14). Comparing month and day against an
    /// explicit list makes the window work across New Year.
    /// </summary>
    public static DateOnly? MatchingDate(DateOnly annual, IReadOnlyList<DateOnly> dates)
    {
        foreach (var date in dates)
        {
            if (Matches(annual, date))
            {
                return date;
            }
        }

        return null;
    }

    /// <summary>
    /// The full years of service an anniversary on <paramref name="date"/> marks, or null when it
    /// marks less than one (DASH-15).
    /// </summary>
    public static int? AnniversaryYears(DateOnly joiningDate, DateOnly date)
    {
        var years = date.Year - joiningDate.Year;
        return years >= 1 ? years : null;
    }

    /// <summary>Which head count bucket a person falls in (DASH-10).</summary>
    public static Registration RegistrationOf(bool activated, bool hasOpenInvitation) =>
        activated ? Registration.Registered
        : hasOpenInvitation ? Registration.YetToRegister
        : Registration.NotInvited;

    /// <summary>
    /// Today's label of a direct report, the first rule that applies winning (DASH-31): Holiday;
    /// approved leave (both halves On leave, one half Half-day leave with the other half's
    /// attendance); Weekend; Checked in (the last punch is a check-in), Checked out; otherwise Not
    /// checked in. Waiting leave changes nothing.
    /// </summary>
    public static TeamDay TodayOf(
        WorkDayKind kind,
        IReadOnlyCollection<DayHalf> approvedLeave,
        IReadOnlyList<PunchKind> punches
    )
    {
        if (kind == WorkDayKind.Holiday)
        {
            return new TeamDay(TeamDayStatus.Holiday, null, null);
        }

        var halves = approvedLeave.Distinct().ToList();
        if (halves.Count >= 2)
        {
            return new TeamDay(TeamDayStatus.OnLeave, null, null);
        }

        if (halves.Count == 1)
        {
            return new TeamDay(TeamDayStatus.HalfDayLeave, halves[0], AttendanceOf(punches));
        }

        return kind == WorkDayKind.Weekend
            ? new TeamDay(TeamDayStatus.Weekend, null, null)
            : new TeamDay(AttendanceOf(punches), null, null);
    }

    /// <summary>The end date a direct report shows as "Leaving on", or null (DASH-31).</summary>
    public static DateOnly? LeavingOn(DateOnly? endDate, DateOnly today) =>
        endDate is { } end && end >= today && end <= today.AddDays(LeavingNoticeDays) ? end : null;

    private static TeamDayStatus AttendanceOf(IReadOnlyList<PunchKind> punches) =>
        punches.Count == 0 ? TeamDayStatus.NotCheckedIn
        : punches[^1] == PunchKind.CheckIn ? TeamDayStatus.CheckedIn
        : TeamDayStatus.CheckedOut;

    private static bool Matches(DateOnly annual, DateOnly date) =>
        (annual.Month == date.Month && annual.Day == date.Day)
        || (
            annual is { Month: 2, Day: 29 }
            && date is { Month: 2, Day: 28 }
            && !DateTime.IsLeapYear(date.Year)
        );
}
