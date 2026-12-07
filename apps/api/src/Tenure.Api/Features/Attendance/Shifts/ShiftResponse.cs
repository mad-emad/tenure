using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary>One shift with its linked holiday sets, as reading, creating and editing it return it.</summary>
public sealed record ShiftResponse(
    Guid Id,
    string Name,
    string Description,
    TagColor Color,
    TimeOnly StartTime,
    TimeOnly EndTime,
    int FullDayMinutes,
    int HalfDayMinutes,
    int ShortfallAllowanceMinutes,
    IReadOnlyList<DayOfWeek> WorkingDays,
    IReadOnlyList<Guid> HolidaySetIds
)
{
    public static async Task<ShiftResponse> LoadAsync(
        AppDbContext db,
        Shift s,
        CancellationToken ct
    )
    {
        var sets = await db.Set<ShiftHolidaySet>()
            .Where(l => l.ShiftId == s.Id)
            .OrderBy(l => l.HolidaySetId)
            .Select(l => l.HolidaySetId)
            .ToListAsync(ct);
        return new ShiftResponse(
            s.Id,
            s.Name,
            s.Description,
            s.Color,
            s.StartTime,
            s.EndTime,
            s.FullDayMinutes,
            s.HalfDayMinutes,
            s.ShortfallAllowanceMinutes,
            [.. s.WorkingDays.Select(d => (DayOfWeek)d)],
            sets
        );
    }
}
