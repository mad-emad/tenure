using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Attendance;

/// <summary>
/// <see cref="IWorkCalendar"/> (05-architecture.md §3.4): each date's kind from the shift in force
/// on it (SHF-21) and the holidays of that shift's sets (SHF-33). A holiday comes before the
/// weekend (ATT-24). A date with no shift in force (before the first change, after the end date)
/// is not a working day, so it is reported as <see cref="WorkDayKind.Weekend"/>.
/// </summary>
public sealed class WorkCalendar(AppDbContext db) : IWorkCalendar
{
    public async Task<IReadOnlyList<WorkDay>> GetDaysAsync(
        Guid employeeId,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        if (from > to)
        {
            return [];
        }

        var window = await AttendanceWrites.WindowAsync(db, employeeId, ct);
        var data = await AttendanceData.LoadAsync(db, window, from, to, ct);
        var schedule = data.Schedule(employeeId);
        return
        [
            .. new DateRange(from, to)
                .Dates()
                .Select(date =>
                {
                    var shift = schedule.ShiftOn(date);
                    if (schedule.HolidayOn(date) is { } holiday)
                    {
                        return new WorkDay(date, WorkDayKind.Holiday, holiday.HolidayId);
                    }

                    return shift is not null && shift.WorksOn(date)
                        ? new WorkDay(date, WorkDayKind.Working, null)
                        : new WorkDay(date, WorkDayKind.Weekend, null);
                }),
        ];
    }
}
