using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary>
/// <c>DELETE /api/v1/holiday-sets/{id}</c>: an Admin deletes a holiday set linked to no shift; its
/// holidays go with it (02-rules/shifts-and-holidays.md SHF-34, X-32).
/// </summary>
public static class DeleteHolidaySet
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteHolidaySet))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var set = await db.RequireAsync<HolidaySet>(id, ct);
        var references = EntityReferences.Of(
            ("Shift", await db.Set<ShiftHolidaySet>().CountAsync(l => l.HolidaySetId == id, ct))
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.Remove(set);
        activity.Record(ActivityAction.Deleted, set);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
