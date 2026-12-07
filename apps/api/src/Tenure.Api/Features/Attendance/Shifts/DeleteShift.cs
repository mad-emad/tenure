using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary>
/// <c>DELETE /api/v1/shifts/{id}</c>: an Admin deletes a shift no shift change names, past,
/// current or future (02-rules/shifts-and-holidays.md SHF-09, X-32). Its holiday-set links go
/// with it.
/// </summary>
public static class DeleteShift
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteShift))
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
        var shift = await db.RequireAsync<Shift>(id, ct);
        var references = EntityReferences.Of(
            (
                "ShiftAssignment",
                await db.Set<ShiftAssignment>().CountAsync(a => a.ShiftId == id, ct)
            )
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        db.RemoveRange(await db.Set<ShiftHolidaySet>().Where(l => l.ShiftId == id).ToListAsync(ct));
        db.Remove(shift);
        activity.Record(ActivityAction.Deleted, shift);
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
