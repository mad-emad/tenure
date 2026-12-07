using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// The steps every punch writer shares (check-in, Admin edit, "mark full day", approved
/// correction): the person's window, the checks of ATT-02 and ATT-70, the tracked day with its
/// punches, and the audit wording of punches (ATT-41, ATT-55).
/// </summary>
internal static class AttendanceWrites
{
    public static Task<PersonWindow> WindowAsync(
        AppDbContext db,
        Guid employeeId,
        CancellationToken ct
    ) =>
        db.Set<Employee>()
            .Where(e => e.Id == employeeId)
            .Select(e => new PersonWindow(e.Id, e.JoiningDate, e.EndDate))
            .SingleAsync(ct);

    /// <summary>ATT-02 and ATT-70: employed on the date, a shift in force, no approved full-day leave.</summary>
    public static void EnsureMayRecord(PersonSchedule schedule, LeavePortion leave, DateOnly date)
    {
        if (!schedule.IsEmployedOn(date))
        {
            throw new DomainException(AttendanceErrors.OutsideEmployment);
        }

        if (schedule.ShiftOn(date) is null)
        {
            throw new DomainException(AttendanceErrors.NoShift);
        }

        if (leave == LeavePortion.Full)
        {
            throw new DomainException(AttendanceErrors.LeaveDay);
        }
    }

    /// <summary>The tracked day of a person and date with its punches; null when it has none.</summary>
    public static async Task<(AttendanceDay? Day, List<AttendancePunch> Punches)> LoadDayAsync(
        AppDbContext db,
        Guid employeeId,
        DateOnly date,
        CancellationToken ct
    )
    {
        var day = await db.Set<AttendanceDay>()
            .SingleOrDefaultAsync(d => d.EmployeeId == employeeId && d.Date == date, ct);
        if (day is null)
        {
            return (null, []);
        }

        var punches = await db.Set<AttendancePunch>()
            .Where(p => p.AttendanceDayId == day.Id)
            .OrderBy(p => p.OccurredAt)
            .ToListAsync(ct);
        return (day, punches);
    }

    /// <summary>"check-in 2027-03-09 09:04 (Self)", the wording of the audit trail.</summary>
    public static string Describe(
        PunchKind kind,
        DateTimeOffset at,
        PunchSource source,
        OrgClock clock
    )
    {
        var local = clock.ToLocal(at);
        var word = kind == PunchKind.CheckIn ? "check-in" : "check-out";
        return $"{word} {local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} ({source})";
    }

    public static string Describe(IEnumerable<AttendancePunch> punches, OrgClock clock) =>
        string.Join(
            ", ",
            punches
                .OrderBy(p => p.OccurredAt)
                .Select(p => Describe(p.Kind, p.OccurredAt, p.Source, clock))
        );
}
