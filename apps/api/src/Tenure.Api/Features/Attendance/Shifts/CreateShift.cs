using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.Shifts;

/// <summary>
/// <c>POST /api/v1/shifts</c>: an Admin adds a shift whose name is not yet used, ignoring letter
/// case (02-rules/shifts-and-holidays.md SHF-01 to SHF-05, SHF-07).
/// </summary>
public static class CreateShift
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateShift))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<ShiftResponse>> Handle(
        ShiftRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.Validate();
        var name = request.Name;
        // The column's collation makes this comparison case-insensitive, like the unique index.
        if (await db.Set<Shift>().AnyAsync(s => s.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var shift = new Shift(
            name,
            request.StartTime!.Value,
            request.EndTime!.Value,
            1,
            1,
            Shift.DefaultWorkingDays
        );
        await request.ApplyAsync(db, shift, clock.Now, ct);
        db.Add(shift);
        activity.Record(ActivityAction.Created, shift);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/shifts/{shift.Id}",
            await ShiftResponse.LoadAsync(db, shift, ct)
        );
    }
}
