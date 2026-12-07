namespace Tenure.Api.Common.Contracts;

/// <summary>
/// The demo story's calendar, which every demo seed shares (09-demo.md §1 and §5.3): the ten
/// holidays as offsets from T, each adjusted to a weekday, and the working days around T. A
/// working day is a Monday to Friday that is not one of those holidays.
/// </summary>
public sealed class DemoCalendar
{
    /// <summary>The ten holidays of 09-demo.md §5.3 as calendar-day offsets from T.</summary>
    public static readonly IReadOnlyList<(string Key, string Name, int Offset)> Holidays =
    [
        ("wellness-day", "Wellness Day", -52),
        ("founders-day", "Founders' Day", -24),
        ("community-day", "Community Day", 4),
        ("volunteer-day", "Volunteer Day", 38),
        ("culture-day", "Culture Day", 73),
        ("recharge-day", "Recharge Day", 109),
        ("family-day", "Family Day", 151),
        ("learning-day", "Learning Day", 198),
        ("northstar-day", "Northstar Day", 246),
        ("quiet-day", "Quiet Day", 301),
    ];

    private readonly HashSet<DateOnly> _holidays;

    public DemoCalendar(DateOnly today)
    {
        Today = today;
        _holidays = [.. Holidays.Select(h => HolidayDate(today, h.Offset))];
    }

    /// <summary>T, the calendar date of the provisioning instant in the organization's zone.</summary>
    public DateOnly Today { get; }

    /// <summary>"Adjusted to a weekday": a Saturday or a Sunday moves to the following Monday.</summary>
    public static DateOnly HolidayDate(DateOnly today, int offset)
    {
        var date = today.AddDays(offset);
        return date.DayOfWeek switch
        {
            DayOfWeek.Saturday => date.AddDays(2),
            DayOfWeek.Sunday => date.AddDays(1),
            _ => date,
        };
    }

    public bool IsWorkingDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !_holidays.Contains(date);

    /// <summary><c>WD+n</c>: the n-th working day strictly after T.</summary>
    public DateOnly After(int n) => Step(Today, n, 1);

    /// <summary><c>WD−n</c>: the n-th working day strictly before T.</summary>
    public DateOnly Before(int n) => Step(Today, n, -1);

    /// <summary>The date itself when it is a working day, else the first working day after it.</summary>
    public DateOnly OnOrAfter(DateOnly date) => IsWorkingDay(date) ? date : Step(date, 1, 1);

    /// <summary>The date itself when it is a working day, else the last working day before it.</summary>
    public DateOnly OnOrBefore(DateOnly date) => IsWorkingDay(date) ? date : Step(date, 1, -1);

    private DateOnly Step(DateOnly from, int n, int direction)
    {
        var date = from;
        for (var found = 0; found < n; )
        {
            date = date.AddDays(direction);
            if (IsWorkingDay(date))
            {
                found++;
            }
        }

        return date;
    }
}
