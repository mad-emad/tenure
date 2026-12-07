using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary>
/// <c>GET /api/v1/holiday-sets/options</c>: every holiday set as <c>{ id, name }</c> for the shift
/// form, unpaged and sorted by name (05-architecture.md API-59). Admin-only (SHF-35).
/// </summary>
public static class ListHolidaySetOptions
{
    public sealed record Item(Guid Id, string Name);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListHolidaySetOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct)
    {
        var options = await db.Set<HolidaySet>()
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new Item(s.Id, s.Name))
            .ToListAsync(ct);
        return TypedResults.Ok(options);
    }
}
