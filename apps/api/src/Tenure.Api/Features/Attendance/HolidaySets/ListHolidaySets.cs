using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary>
/// <c>GET /api/v1/holiday-sets</c>: the paged holiday-set list with each set's multiplier, number
/// of holidays, next holiday from today and number of linked shifts (SHF-30, SHF-35). Admin-only.
/// </summary>
public static class ListHolidaySets
{
    public sealed class Item
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public decimal PayMultiplier { get; init; }
        public int HolidayCount { get; init; }
        public DateOnly? NextHoliday { get; init; }
        public int ShiftCount { get; init; }
    }

    private static readonly SortKeys<Item> Sorts = new("name")
    {
        ["name"] = s => s.Name,
        ["payMultiplier"] = s => s.PayMultiplier,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListHolidaySets))
            .WithDescription("`q` searches the holiday set name.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var page = await db.Set<HolidaySet>()
            .AsNoTracking()
            .WhereSearch(paging.Q, s => s.Name)
            .Select(s => new Item
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                PayMultiplier = s.PayMultiplier,
                HolidayCount = db.Set<Holiday>().Count(h => h.HolidaySetId == s.Id),
                NextHoliday = db.Set<Holiday>()
                    .Where(h => h.HolidaySetId == s.Id && h.Date >= today)
                    .OrderBy(h => h.Date)
                    .Select(h => (DateOnly?)h.Date)
                    .FirstOrDefault(),
                ShiftCount = db.Set<ShiftHolidaySet>().Count(l => l.HolidaySetId == s.Id),
            })
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);
        return TypedResults.Ok(page);
    }
}
