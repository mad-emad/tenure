using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.AttendanceDays;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// <see cref="IDailyAttendance"/>: for each day of a range, how many people were absent (ATT-30's
/// Absent status) and whether it was a Holiday or a Weekend for most of the people employed on it,
/// for the sign-in activity chart (DASH-16). It labels every person employed in the range with the
/// same fixed queries as the organization's attendance (ATT-63); a day from the current work date
/// on counts no one as absent yet.
/// </summary>
public sealed class DailyAttendance(AppDbContext db, OrgClock clock) : IDailyAttendance
{
    public async Task<IReadOnlyDictionary<DateOnly, OrgDay>> PerDayAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        if (from > to)
        {
            return new Dictionary<DateOnly, OrgDay>();
        }

        var range = new DateRange(from, to);
        var people = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.JoiningDate <= range.To && (e.EndDate == null || e.EndDate >= range.From))
            .Select(e => new PersonWindow(e.Id, e.JoiningDate, e.EndDate))
            .ToListAsync(ct);

        var periods = await PersonAttendance.ForPeopleAsync(db, clock, people, range, ct);
        var tally = new Dictionary<DateOnly, DayTally>();
        foreach (var person in people)
        {
            var period = periods[person.Id];
            foreach (var day in period.Data.Days(person.Id, period.Range, period.CurrentWorkDate))
            {
                var counted = tally.GetValueOrDefault(day.Date) ?? new DayTally();
                counted.Add(day.Status, day.Date < period.CurrentWorkDate);
                tally[day.Date] = counted;
            }
        }

        return tally.ToDictionary(t => t.Key, t => t.Value.ToDay());
    }

    private sealed class DayTally
    {
        private int _people;
        private int _absent;
        private int _holiday;
        private int _weekend;

        public void Add(AttendanceStatus status, bool past)
        {
            _people++;
            if (status == AttendanceStatus.Absent && past)
            {
                _absent++;
            }

            if (status == AttendanceStatus.Holiday)
            {
                _holiday++;
            }

            if (status == AttendanceStatus.Weekend)
            {
                _weekend++;
            }
        }

        public OrgDay ToDay() =>
            new(
                _absent,
                _holiday * 2 > _people ? DayOff.Holiday
                    : _weekend * 2 > _people ? DayOff.Weekend
                    : null
            );
    }
}
