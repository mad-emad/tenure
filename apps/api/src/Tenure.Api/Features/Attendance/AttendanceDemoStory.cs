using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// What the two attendance demo seeds share (09-demo.md §1 and §5.3): the calendar of working
/// days around T, and the roster as the People and Leave seeds left it. The demo profile saves
/// once at the end (05-architecture.md §3.4), so rows of earlier seeds are read from the change
/// tracker as well as from the database.
/// </summary>
internal static class AttendanceDemoStory
{
    public const string EmployeeNumberPrefix = "NSL-";

    /// <summary>The ten holidays of 09-demo.md §5.3 as calendar-day offsets from T.</summary>
    public static readonly (string Key, string Name, int Offset)[] Holidays =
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

    public static HashSet<DateOnly> HolidayDates(DateOnly today) =>
        [.. Holidays.Select(h => HolidayDate(today, h.Offset))];

    public static bool IsWorkingDay(DateOnly date, HashSet<DateOnly> holidays) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !holidays.Contains(date);

    /// <summary><c>WD−n</c>: the n-th working day strictly before T.</summary>
    public static DateOnly WorkingDaysBefore(DateOnly today, int n, HashSet<DateOnly> holidays)
    {
        var date = today;
        for (var found = 0; found < n; )
        {
            date = date.AddDays(-1);
            if (IsWorkingDay(date, holidays))
            {
                found++;
            }
        }

        return date;
    }

    /// <summary>The roster number r of <c>NSL-1000+r</c>, or null for anyone else.</summary>
    public static int? RosterNumber(string employeeNumber) =>
        employeeNumber.StartsWith(EmployeeNumberPrefix, StringComparison.Ordinal)
        && int.TryParse(
            employeeNumber.AsSpan(EmployeeNumberPrefix.Length),
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out var number
        )
        && number > 1000
            ? number - 1000
            : null;

    /// <summary>Rows of <typeparamref name="T"/> saved or added in this unit of work.</summary>
    public static async Task<List<T>> AllAsync<T>(AppDbContext db, CancellationToken ct)
        where T : class
    {
        var saved = await db.Set<T>().ToListAsync(ct);
        var added = db
            .ChangeTracker.Entries<T>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity);
        return [.. saved.Concat(added).Distinct()];
    }

    /// <summary>The roster people by number, with whether they may have attendance (SEED-25).</summary>
    public static async Task<Dictionary<int, RosterPerson>> RosterAsync(
        AppDbContext db,
        CancellationToken ct
    )
    {
        var invited = (await AllAsync<Account>(db, ct))
            .Where(a => a.ActivatedAt is null)
            .Select(a => a.Id)
            .ToHashSet();
        return (await AllAsync<Employee>(db, ct))
            .Select(e => (Number: RosterNumber(e.EmployeeNumber), Employee: e))
            .Where(x => x.Number is not null)
            .ToDictionary(
                x => x.Number!.Value,
                x => new RosterPerson(
                    x.Number!.Value,
                    x.Employee.Id,
                    x.Employee.JoiningDate,
                    x.Employee.EndDate,
                    !invited.Contains(x.Employee.Id)
                )
            );
    }

    /// <summary>Approved leave by person and date: which halves are taken.</summary>
    public static async Task<Dictionary<(Guid, DateOnly), LeavePortion>> ApprovedLeaveAsync(
        AppDbContext db,
        CancellationToken ct
    )
    {
        var approved = (await AllAsync<LeaveRequest>(db, ct))
            .Where(r => r.Status == LeaveRequestStatus.Approved)
            .Select(r => r.Id)
            .ToHashSet();
        return (await AllAsync<LeaveRequestDay>(db, ct))
            .Where(d => d.IsActive && approved.Contains(d.LeaveRequestId))
            .GroupBy(d => (d.EmployeeId, d.Date))
            .ToDictionary(g => g.Key, g => AttendanceRules.Portion([.. g.Select(d => d.Half)]));
    }
}

/// <summary>One person of the demo roster as the attendance seeds need them.</summary>
internal sealed record RosterPerson(
    int Number,
    Guid Id,
    DateOnly JoiningDate,
    DateOnly? EndDate,
    bool MayHaveAttendance
);
