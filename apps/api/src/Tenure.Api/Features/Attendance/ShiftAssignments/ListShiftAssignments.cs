using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.ShiftAssignments;

/// <summary>
/// <c>GET /api/v1/shift-assignments?employeeId=</c>: one person's shift history as periods, for
/// an Admin (02-rules/shifts-and-holidays.md SHF-25, SHF-26). The earliest change is marked,
/// because it cannot be deleted.
/// </summary>
public static class ListShiftAssignments
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListShiftAssignments))
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<IReadOnlyList<ShiftPeriodResponse>>> Handle(
        [Required] Guid employeeId,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        await db.RequireReferenceAsync<Employee>(employeeId, "employeeId", ct);
        return TypedResults.Ok(await ShiftHistory.LoadAsync(db, employeeId, clock.Today, ct));
    }
}
