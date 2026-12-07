using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary><c>GET /api/v1/shifts/{id}</c>: one shift with its holiday sets, for the edit form (SHF-07).</summary>
public static class GetShift
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{id:guid}", Handle)
            .WithName(nameof(GetShift))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<ShiftResponse>> Handle(
        Guid id,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var shift = await db.RequireAsync<Shift>(id, ct);
        return TypedResults.Ok(await ShiftResponse.LoadAsync(db, shift, ct));
    }
}
