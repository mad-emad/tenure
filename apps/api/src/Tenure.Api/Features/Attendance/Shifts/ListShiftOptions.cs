using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary>
/// <c>GET /api/v1/shifts/options</c>: every shift as <c>{ id, name, color }</c> for a select,
/// unpaged and sorted by name (05-architecture.md API-59). Admin-only, like the shift list (SHF-07).
/// </summary>
public static class ListShiftOptions
{
    public sealed record Item(Guid Id, string Name, TagColor Color);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/options", Handle)
            .WithName(nameof(ListShiftOptions))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<List<Item>>> Handle(AppDbContext db, CancellationToken ct)
    {
        var options = await db.Set<Shift>()
            .AsNoTracking()
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new Item(s.Id, s.Name, s.Color))
            .ToListAsync(ct);
        return TypedResults.Ok(options);
    }
}
