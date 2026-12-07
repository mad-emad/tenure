using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.ShiftAssignments;

/// <summary>
/// <c>DELETE /api/v1/shift-assignments/{id}</c>: an Admin deletes a shift change other than the
/// person's earliest; the previous shift then runs over its dates (SHF-25).
/// </summary>
public static class DeleteShiftAssignment
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteShiftAssignment))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var assignment = await db.RequireAsync<ShiftAssignment>(id, ct);
        var earlier = await db.Set<ShiftAssignment>()
            .Where(a => a.EmployeeId == assignment.EmployeeId && a.StartsOn < assignment.StartsOn)
            .OrderByDescending(a => a.StartsOn)
            .Select(a => (Guid?)a.ShiftId)
            .FirstOrDefaultAsync(ct);
        if (earlier is null)
        {
            // Deleting the earliest change would leave days of employment without a shift.
            throw new DomainException(
                AttendanceErrors.NoShift,
                "The earliest shift change cannot be deleted. Replace its shift instead."
            );
        }

        var names = await db.Set<Shift>()
            .Where(s => s.Id == assignment.ShiftId || s.Id == earlier)
            .ToDictionaryAsync(s => s.Id, s => s.Name, ct);
        var person = await db.Set<Employee>().SingleAsync(e => e.Id == assignment.EmployeeId, ct);
        db.Remove(assignment);
        activity.Record(
            ActivityAction.ShiftChanged,
            person,
            new ActivityDetails(
                [new FieldChange("shift", names[assignment.ShiftId], names[earlier.Value])],
                $"Shift change from {assignment.StartsOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)} deleted"
            )
        );
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }
}
