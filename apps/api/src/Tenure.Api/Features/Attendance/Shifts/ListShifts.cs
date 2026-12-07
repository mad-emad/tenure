using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary>
/// <c>GET /api/v1/shifts</c>: the paged shift list with the number of people currently on each
/// shift, whose employment has not ended (02-rules/shifts-and-holidays.md SHF-07). Admin-only.
/// </summary>
public static class ListShifts
{
    public sealed record Item(
        Guid Id,
        string Name,
        TagColor Color,
        TimeOnly StartTime,
        TimeOnly EndTime,
        int FullDayMinutes,
        int HalfDayMinutes,
        int ShortfallAllowanceMinutes,
        IReadOnlyList<DayOfWeek> WorkingDays,
        int PeopleCount
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public TagColor Color { get; init; }
        public TimeOnly StartTime { get; init; }
        public TimeOnly EndTime { get; init; }
        public int FullDayMinutes { get; init; }
        public int HalfDayMinutes { get; init; }
        public int ShortfallAllowanceMinutes { get; init; }
        public int[] WorkingDays { get; init; } = [];
        public int PeopleCount { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name")
    {
        ["name"] = s => s.Name,
        ["startTime"] = s => s.StartTime,
        ["peopleCount"] = s => s.PeopleCount,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListShifts))
            .WithDescription("`q` searches the shift name.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        // People on a shift today: not ended, and their latest change on or before today names it (SHF-21).
        var page = await db.Set<Shift>()
            .AsNoTracking()
            .WhereSearch(paging.Q, s => s.Name)
            .Select(s => new Row
            {
                Id = s.Id,
                Name = s.Name,
                Color = s.Color,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                FullDayMinutes = s.FullDayMinutes,
                HalfDayMinutes = s.HalfDayMinutes,
                ShortfallAllowanceMinutes = s.ShortfallAllowanceMinutes,
                WorkingDays = s.WorkingDays,
                PeopleCount = db.Set<Employee>()
                    .Count(e =>
                        (e.EndDate == null || e.EndDate >= today)
                        && db.Set<ShiftAssignment>()
                            .Where(a => a.EmployeeId == e.Id && a.StartsOn <= today)
                            .OrderByDescending(a => a.StartsOn)
                            .Select(a => (Guid?)a.ShiftId)
                            .FirstOrDefault() == s.Id
                    ),
            })
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(
            new PagedResponse<Item>(
                [
                    .. page.Items.Select(r => new Item(
                        r.Id,
                        r.Name,
                        r.Color,
                        r.StartTime,
                        r.EndTime,
                        r.FullDayMinutes,
                        r.HalfDayMinutes,
                        r.ShortfallAllowanceMinutes,
                        [.. r.WorkingDays.Select(d => (DayOfWeek)d)],
                        r.PeopleCount
                    )),
                ],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }
}
