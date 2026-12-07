using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;

namespace Tenure.Api.Features.Attendance.HolidaySets;

/// <summary>
/// <c>POST /api/v1/holiday-sets</c>: an Admin adds a holiday set with its holidays and the shifts
/// it applies to (02-rules/shifts-and-holidays.md SHF-30 to SHF-32, SHF-35).
/// </summary>
public static class CreateHolidaySet
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(CreateHolidaySet))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<HolidaySetResponse>> Handle(
        HolidaySetRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        request.Validate();
        var name = request.Name;
        if (await db.Set<HolidaySet>().AnyAsync(s => s.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var set = new HolidaySet(name, request.Description ?? "", HolidaySet.MinPayMultiplier);
        db.Add(set);
        var changes = await request.ApplyAsync(db, set, isNew: true, clock.Now, ct);
        activity.Record(ActivityAction.Created, set, new ActivityDetails(changes));
        await db.SaveChangesAsync(ct);

        return TypedResults.Created(
            $"/api/v1/holiday-sets/{set.Id}",
            await HolidaySetResponse.LoadAsync(db, set, ct)
        );
    }
}
