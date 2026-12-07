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
/// <c>PUT /api/v1/holiday-sets/{id}</c>: an Admin saves a holiday set with its whole holiday list
/// and shift links in one transaction and one audit event (SHF-32). Labels and leave costs change
/// from that moment, past days included (SHF-36).
/// </summary>
public static class UpdateHolidaySet
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateHolidaySet))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<HolidaySetResponse>> Handle(
        Guid id,
        HolidaySetRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var set = await db.RequireAsync<HolidaySet>(id, ct);
        request.Validate();
        var name = request.Name;
        if (await db.Set<HolidaySet>().AnyAsync(s => s.Id != id && s.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var changes = await request.ApplyAsync(db, set, isNew: false, clock.Now, ct);
        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, set, new ActivityDetails(changes));
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(await HolidaySetResponse.LoadAsync(db, set, ct));
    }
}
