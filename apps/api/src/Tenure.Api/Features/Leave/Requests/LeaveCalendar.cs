using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Balances;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class LeaveCalendar
{
    public sealed record Entry(
        LeaveEmployee Employee,
        DateOnly Date,
        IReadOnlyList<DayHalf> Halves,
        LeaveRequestStatus Status,
        Guid RequestId
    );

    public sealed record HolidayEntry(LeaveEmployee Employee, DateOnly Date, string Name);

    public sealed record CalendarResponse(
        IReadOnlyList<Entry> Leave,
        IReadOnlyList<HolidayEntry> Holidays
    );

    public static async Task<CalendarResponse> ReadAsync(
        AppDbContext db,
        IWorkCalendar calendar,
        IQueryable<Employee> team,
        DateOnly start,
        DateOnly end,
        bool includeWaiting,
        bool includeHolidays,
        CancellationToken ct
    )
    {
        var (people, byPerson) = await LoadAsync(db, team, start, end, includeWaiting, ct);
        List<Entry> entries = [];
        List<(LeaveEmployee Person, DateOnly Date, Guid Id)> holidayRows = [];
        foreach (var person in people)
        {
            if (!includeHolidays && !byPerson.Contains(person.Id))
            {
                continue;
            }

            var days = (await calendar.GetDaysAsync(person.Id, start, end, ct)).ToDictionary(day =>
                day.Date
            );
            var label = new LeaveEmployee(person.Id, person.Name);
            foreach (
                var group in byPerson[person.Id]
                    .GroupBy(row => (row.Date, row.RequestId, row.Status))
            )
            {
                if (
                    days.TryGetValue(group.Key.Date, out var day)
                    && LeaveRules.IsWorkingDay(day.Kind, day.Date, person.Employment)
                )
                {
                    entries.Add(
                        new Entry(
                            label,
                            group.Key.Date,
                            [.. group.Select(row => row.Half).Order()],
                            group.Key.Status,
                            group.Key.RequestId
                        )
                    );
                }
            }

            if (includeHolidays)
            {
                holidayRows.AddRange(
                    days.Values.Where(day =>
                            day.HolidayId.HasValue && person.Employment.Contains(day.Date)
                        )
                        .Select(day => (label, day.Date, day.HolidayId!.Value))
                );
            }
        }

        return await DescribeAsync(db, entries, holidayRows, ct);
    }

    private static async Task<CalendarResponse> DescribeAsync(
        AppDbContext db,
        List<Entry> entries,
        List<(LeaveEmployee Person, DateOnly Date, Guid Id)> holidayRows,
        CancellationToken ct
    )
    {
        var holidayIds = holidayRows.Select(row => row.Id).Distinct().ToList();
        var names =
            holidayIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await db.Set<Holiday>()
                    .AsNoTracking()
                    .Where(row => holidayIds.Contains(row.Id))
                    .ToDictionaryAsync(row => row.Id, row => row.Name, ct);
        return new CalendarResponse(
            [
                .. entries
                    .OrderBy(entry => entry.Date)
                    .ThenBy(entry => entry.Employee.Name, StringComparer.OrdinalIgnoreCase),
            ],
            [
                .. holidayRows
                    .OrderBy(row => row.Date)
                    .Select(row => new HolidayEntry(row.Person, row.Date, names[row.Id])),
            ]
        );
    }

    private sealed record CalendarHalf(
        Guid EmployeeId,
        DateOnly Date,
        DayHalf Half,
        Guid RequestId,
        LeaveRequestStatus Status
    );

    private static async Task<(
        List<LeavePerson> People,
        ILookup<Guid, CalendarHalf> Halves
    )> LoadAsync(
        AppDbContext db,
        IQueryable<Employee> team,
        DateOnly start,
        DateOnly end,
        bool includeWaiting,
        CancellationToken ct
    )
    {
        var people = await team.OrderBy(person => person.Name)
            .ThenBy(person => person.Id)
            .Select(person => new LeavePerson(
                person.Id,
                person.Name,
                person.CompanyId,
                person.DepartmentId,
                new EmploymentWindow(person.JoiningDate, person.EndDate)
            ))
            .ToListAsync(ct);
        var ids = people.Select(person => person.Id).ToList();
        var records = await (
            from day in db.Set<LeaveRequestDay>()
            join request in db.Set<LeaveRequest>() on day.LeaveRequestId equals request.Id
            where
                ids.Contains(day.EmployeeId)
                && day.IsActive
                && day.Date >= start
                && day.Date <= end
                && (includeWaiting || request.Status == LeaveRequestStatus.Approved)
            select new CalendarHalf(day.EmployeeId, day.Date, day.Half, request.Id, request.Status)
        ).ToListAsync(ct);

        return (people, records.ToLookup(row => row.EmployeeId));
    }

    public static async Task<IReadOnlyList<Entry>> OtherReportsAsync(
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        LeaveRequest request,
        IReadOnlySet<DateOnly> dates,
        DateOnly today,
        CancellationToken ct
    )
    {
        if (dates.Count == 0)
        {
            return [];
        }

        var team = access
            .Scope(db.Set<Employee>(), ListScope.Team, person => person.Id)
            .Where(person =>
                person.Id != request.EmployeeId
                && (person.EndDate == null || person.EndDate >= today)
            );
        var result = await ReadAsync(
            db,
            calendar,
            team,
            dates.Min(),
            dates.Max(),
            includeWaiting: false,
            includeHolidays: false,
            ct
        );
        return [.. result.Leave.Where(entry => dates.Contains(entry.Date))];
    }
}
