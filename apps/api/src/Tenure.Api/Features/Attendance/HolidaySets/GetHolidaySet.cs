using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary><c>GET /api/v1/holiday-sets/{id}</c>: one holiday set with its holidays and shifts (SHF-35).</summary>
public static class GetHolidaySet
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetHolidaySet))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<HolidaySetResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var set = await db.RequireAsync<HolidaySet>(id, ct);
        return TypedResults.Ok(await HolidaySetResponse.LoadAsync(db, set, ct));
    }
}
