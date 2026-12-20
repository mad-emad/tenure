using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>A person's employment window, the input of <see cref="AttendanceData"/>.</summary>
public sealed record PersonWindow(Guid Id, DateOnly JoiningDate, DateOnly? EndDate);

/// <summary>A stored punch with its day, as the views read it.</summary>
public sealed record LoadedPunch(
    Guid Id,
    Guid DayId,
    Guid EmployeeId,
    DateOnly Date,
    PunchKind Kind,
    DateTimeOffset OccurredAt,
    PunchSource Source
);

/// <summary>
/// Everything the day calculator needs for a set of people and a range, read with a fixed number
/// of queries whatever the number of people or days (02-rules/attendance.md ATT-63): their shift
/// changes, the shifts, the holidays of the linked sets, approved leave days and punches.
/// </summary>
public sealed class AttendanceData
{
    private readonly Dictionary<Guid, PersonSchedule> _schedules;
    private readonly ILookup<(Guid, DateOnly), LoadedPunch> _punches;
    private readonly ILookup<(Guid, DateOnly), DayHalf> _leave;

    private AttendanceData(
        Dictionary<Guid, PersonSchedule> schedules,
        ILookup<(Guid, DateOnly), LoadedPunch> punches,
        ILookup<(Guid, DateOnly), DayHalf> leave
    )
    {
        _schedules = schedules;
        _punches = punches;
        _leave = leave;
    }

    public static async Task<AttendanceData> LoadAsync(
        AppDbContext db,
        IReadOnlyCollection<PersonWindow> people,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        var ids = people.Select(p => p.Id).Distinct().ToList();
        var schedules = await SchedulesAsync(db, people, from, to, ct);
        var leave = await ApprovedLeaveAsync(db, ids, from, to, ct);
        var punches = await PunchesAsync(db, ids, from, to, ct);

        return new AttendanceData(
            schedules,
            punches.ToLookup(p => (p.EmployeeId, p.Date)),
            leave.ToLookup(l => (l.EmployeeId, l.Date), l => l.Half)
        );
    }

    /// <summary>Loads one person.</summary>
    public static Task<AttendanceData> LoadAsync(
        AppDbContext db,
        PersonWindow person,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    ) => LoadAsync(db, [person], from, to, ct);

    /// <summary>
    /// One person's shifts and holidays only, for <see cref="IWorkCalendar"/> callers that need
    /// no punches or leave (05-architecture.md §3.4): three queries instead of five.
    /// </summary>
    public static async Task<PersonSchedule> LoadScheduleAsync(
        AppDbContext db,
        PersonWindow person,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    ) => (await SchedulesAsync(db, [person], from, to, ct))[person.Id];

    // Each person's shift changes with their shifts, and the holidays of the linked sets.
    private static async Task<Dictionary<Guid, PersonSchedule>> SchedulesAsync(
        AppDbContext db,
        IReadOnlyCollection<PersonWindow> people,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        var ids = people.Select(p => p.Id).Distinct().ToList();
        var changes = await db.Set<ShiftAssignment>()
            .AsNoTracking()
            .Where(a => ids.Contains(a.EmployeeId))
            .Select(a => new
            {
                a.EmployeeId,
                a.StartsOn,
                a.ShiftId,
            })
            .ToListAsync(ct);
        var shiftIds = changes.Select(c => c.ShiftId).Distinct().ToList();
        var shifts = await db.Set<Shift>()
            .AsNoTracking()
            .Where(s => shiftIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, ct);
        // A work date may start the day before the range (SHF-10), so holidays one day wider.
        var holidays = await HolidaysAsync(db, shiftIds, from.AddDays(-1), to.AddDays(1), ct);

        var byPerson = changes.ToLookup(c => c.EmployeeId);
        var holidaysByShift = holidays.ToLookup(h => h.ShiftId);
        return people
            .DistinctBy(p => p.Id)
            .ToDictionary(
                p => p.Id,
                p =>
                {
                    var periods = byPerson[p.Id]
                        .Select(c => new ShiftPeriod(c.StartsOn, shifts[c.ShiftId]))
                        .ToList();
                    return new PersonSchedule(
                        p.JoiningDate,
                        p.EndDate,
                        periods,
                        periods
                            .Select(x => x.Shift.Id)
                            .Distinct()
                            .SelectMany(s => holidaysByShift[s])
                    );
                }
            );
    }

    public PersonSchedule Schedule(Guid employeeId) => _schedules[employeeId];

    public IReadOnlyList<LoadedPunch> Punches(Guid employeeId, DateOnly date) =>
        [.. _punches[(employeeId, date)].OrderBy(p => p.OccurredAt)];

    public LeavePortion Leave(Guid employeeId, DateOnly date) =>
        AttendanceRules.Portion(_leave[(employeeId, date)]);

    /// <summary>The day calculator applied to one date of a person (ATT-20).</summary>
    public DayResult? Day(Guid employeeId, DateOnly date, DateOnly currentWorkDate)
    {
        var schedule = Schedule(employeeId);
        return AttendanceRules.Day(
            date,
            [.. Punches(employeeId, date).Select(p => new PunchFact(p.Kind, p.OccurredAt))],
            schedule.ShiftOn(date),
            schedule.HolidayOn(date),
            Leave(employeeId, date),
            schedule.IsEmployedOn(date),
            currentWorkDate
        );
    }

    /// <summary>Every date of the range that is part of the person's attendance (ATT-60).</summary>
    public IReadOnlyList<DayResult> Days(
        Guid employeeId,
        DateRange range,
        DateOnly currentWorkDate
    ) => [.. range.Dates().Select(d => Day(employeeId, d, currentWorkDate)).OfType<DayResult>()];

    private static Task<List<LinkedHoliday>> HolidaysAsync(
        AppDbContext db,
        List<Guid> shiftIds,
        DateOnly first,
        DateOnly last,
        CancellationToken ct
    ) =>
        (
            from link in db.Set<ShiftHolidaySet>()
            join set in db.Set<HolidaySet>() on link.HolidaySetId equals set.Id
            join holiday in db.Set<Holiday>() on set.Id equals holiday.HolidaySetId
            where shiftIds.Contains(link.ShiftId) && holiday.Date >= first && holiday.Date <= last
            select new LinkedHoliday(
                link.ShiftId,
                holiday.Id,
                holiday.Date,
                holiday.Name,
                set.PayMultiplier,
                set.Name
            )
        )
            .AsNoTracking()
            .ToListAsync(ct);

    private static Task<List<ApprovedHalf>> ApprovedLeaveAsync(
        AppDbContext db,
        List<Guid> ids,
        DateOnly first,
        DateOnly last,
        CancellationToken ct
    ) =>
        (
            from day in db.Set<LeaveRequestDay>()
            join request in db.Set<LeaveRequest>() on day.LeaveRequestId equals request.Id
            where
                request.Status == LeaveRequestStatus.Approved
                && ids.Contains(day.EmployeeId)
                && day.Date >= first
                && day.Date <= last
            select new ApprovedHalf(day.EmployeeId, day.Date, day.Half)
        )
            .AsNoTracking()
            .ToListAsync(ct);

    private static Task<List<LoadedPunch>> PunchesAsync(
        AppDbContext db,
        List<Guid> ids,
        DateOnly first,
        DateOnly last,
        CancellationToken ct
    ) =>
        (
            from punch in db.Set<AttendancePunch>()
            join day in db.Set<AttendanceDay>() on punch.AttendanceDayId equals day.Id
            where ids.Contains(day.EmployeeId) && day.Date >= first && day.Date <= last
            orderby punch.OccurredAt
            select new LoadedPunch(
                punch.Id,
                day.Id,
                day.EmployeeId,
                day.Date,
                punch.Kind,
                punch.OccurredAt,
                punch.Source
            )
        )
            .AsNoTracking()
            .ToListAsync(ct);

    private sealed record ApprovedHalf(Guid EmployeeId, DateOnly Date, DayHalf Half);
}
