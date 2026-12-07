using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.ShiftAssignments;

/// <summary>One period of a person's shift history (02-rules/shifts-and-holidays.md SHF-26).</summary>
public sealed record ShiftPeriodResponse(
    Guid Id,
    Guid ShiftId,
    string ShiftName,
    TagColor Color,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    bool IsCurrent,
    bool IsEarliest,
    string Note
);

/// <summary>A person's shift history as periods: each ends the day before the next change.</summary>
public static class ShiftHistory
{
    public static async Task<IReadOnlyList<ShiftPeriodResponse>> LoadAsync(
        AppDbContext db,
        Guid employeeId,
        DateOnly today,
        CancellationToken ct
    )
    {
        var rows = await (
            from a in db.Set<ShiftAssignment>()
            join s in db.Set<Shift>() on a.ShiftId equals s.Id
            where a.EmployeeId == employeeId
            orderby a.StartsOn
            select new
            {
                a.Id,
                a.ShiftId,
                s.Name,
                s.Color,
                a.StartsOn,
                a.Note,
            }
        )
            .AsNoTracking()
            .ToListAsync(ct);

        return
        [
            .. rows.Select(
                (r, i) =>
                {
                    DateOnly? endsOn = i + 1 < rows.Count ? rows[i + 1].StartsOn.AddDays(-1) : null;
                    return new ShiftPeriodResponse(
                        r.Id,
                        r.ShiftId,
                        r.Name,
                        r.Color,
                        r.StartsOn,
                        endsOn,
                        r.StartsOn <= today && (endsOn is null || endsOn >= today),
                        i == 0,
                        r.Note
                    );
                }
            ),
        ];
    }
}
