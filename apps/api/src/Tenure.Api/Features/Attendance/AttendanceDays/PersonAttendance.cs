using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>
/// One person's attendance over a requested range (02-rules/attendance.md ATT-60): the clamped
/// range, the current work date, the labelled days, the summary and the current shift. My
/// attendance and a person's attendance read it the same way, so both show the same statuses.
/// </summary>
public sealed record PersonAttendance(
    AttendanceData Data,
    DateRange Range,
    DateOnly CurrentWorkDate,
    IReadOnlyList<DayResponse> Days,
    AttendanceSummary Summary,
    CurrentShiftResponse? Shift
)
{
    public static async Task<PersonAttendance> LoadAsync(
        AppDbContext db,
        OrgClock clock,
        Guid employeeId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken ct
    )
    {
        var window = await AttendanceWrites.WindowAsync(db, employeeId, ct);
        var today = clock.Today;
        var range = AttendanceRules.ClampRange(from, to, window.JoiningDate, window.EndDate, today);
        // The current work date lies within a day of today (SHF-10), so load that much more.
        var loadFrom = Earlier(range.From, today.AddDays(-1));
        var loadTo = Later(range.To, today.AddDays(1));
        var data = await AttendanceData.LoadAsync(db, window, loadFrom, loadTo, ct);
        var schedule = data.Schedule(employeeId);
        var current = schedule.WorkDate(clock.Now, clock.Zone);
        var results = data.Days(employeeId, range, current);
        return new PersonAttendance(
            data,
            range,
            current,
            DayResponse.List(data, employeeId, results, clock),
            AttendanceRules.Summarize(results, current),
            CurrentShiftResponse.For(schedule, today)
        );
    }

    /// <summary>
    /// The attendance of a page of people over one requested range, before clamping, each clamped
    /// to their own employment and to today, read with the fixed queries of
    /// <see cref="AttendanceData"/> (ATT-63). A range after today gives each person no days.
    /// </summary>
    public static async Task<IReadOnlyDictionary<Guid, PersonPeriod>> ForPeopleAsync(
        AppDbContext db,
        OrgClock clock,
        IReadOnlyCollection<PersonWindow> people,
        DateRange requested,
        CancellationToken ct
    )
    {
        if (people.Count == 0)
        {
            return new Dictionary<Guid, PersonPeriod>();
        }

        var today = clock.Today;
        var data = await AttendanceData.LoadAsync(
            db,
            people,
            Earlier(requested.From, today.AddDays(-1)),
            Later(Earlier(requested.To, today), today.AddDays(1)),
            ct
        );
        var now = clock.Now;
        return people.ToDictionary(
            p => p.Id,
            p =>
            {
                var range = AttendanceRules.ClampRange(
                    requested.From,
                    requested.To,
                    p.JoiningDate,
                    p.EndDate,
                    today
                );
                var current = data.Schedule(p.Id).WorkDate(now, clock.Zone);
                var days = data.Days(p.Id, range, current);
                return new PersonPeriod(
                    data,
                    range,
                    current,
                    AttendanceRules.Summarize(days, current)
                );
            }
        );
    }

    private static DateOnly Earlier(DateOnly a, DateOnly b) => a < b ? a : b;

    private static DateOnly Later(DateOnly a, DateOnly b) => a > b ? a : b;
}

/// <summary>One person's clamped range and summary in a list (ATT-62, ATT-63).</summary>
public sealed record PersonPeriod(
    AttendanceData Data,
    DateRange Range,
    DateOnly CurrentWorkDate,
    AttendanceSummary Summary
);
