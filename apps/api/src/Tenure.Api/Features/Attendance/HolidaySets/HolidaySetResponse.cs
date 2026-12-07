using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary>One holiday set with its holidays and linked shifts.</summary>
public sealed record HolidaySetResponse(
    Guid Id,
    string Name,
    string Description,
    decimal PayMultiplier,
    IReadOnlyList<HolidaySetResponse.HolidayItem> Holidays,
    IReadOnlyList<Guid> ShiftIds
)
{
    public sealed record HolidayItem(Guid Id, DateOnly Date, string Name);

    public static async Task<HolidaySetResponse> LoadAsync(
        AppDbContext db,
        HolidaySet set,
        CancellationToken ct
    )
    {
        var holidays = await db.Set<Holiday>()
            .AsNoTracking()
            .Where(h => h.HolidaySetId == set.Id)
            .OrderBy(h => h.Date)
            .Select(h => new HolidayItem(h.Id, h.Date, h.Name))
            .ToListAsync(ct);
        var shifts = await db.Set<ShiftHolidaySet>()
            .Where(l => l.HolidaySetId == set.Id)
            .OrderBy(l => l.ShiftId)
            .Select(l => l.ShiftId)
            .ToListAsync(ct);
        return new HolidaySetResponse(
            set.Id,
            set.Name,
            set.Description,
            set.PayMultiplier,
            holidays,
            shifts
        );
    }
}
