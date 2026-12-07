using System.Globalization;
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
/// <c>PUT /api/v1/shifts/{id}</c>: an Admin edits a shift. The change applies to every day on the
/// shift, past days included, because labels are computed when read (SHF-08).
/// </summary>
public static class UpdateShift
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateShift))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<ShiftResponse>> Handle(
        Guid id,
        ShiftRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var shift = await db.RequireAsync<Shift>(id, ct);
        request.Validate();
        var name = request.Name;
        if (await db.Set<Shift>().AnyAsync(s => s.Id != id && s.Name == name, ct))
        {
            throw DomainException.Taken("name");
        }

        var before = await ShiftResponse.LoadAsync(db, shift, ct);
        await request.ApplyAsync(db, shift, clock.Now, ct);
        var after = await ShiftResponse.LoadAsync(db, shift, ct) with
        {
            HolidaySetIds = [.. (request.HolidaySetIds ?? []).Distinct().Order()],
        };

        // The audit event lists each changed field with its old and new value (ACT-01).
        List<FieldChange> changes = [];
        void Compare(string field, object a, object b)
        {
            var from = Format(a);
            var to = Format(b);
            if (!string.Equals(from, to, StringComparison.Ordinal))
            {
                changes.Add(new FieldChange(field, from, to));
            }
        }

        Compare("name", before.Name, after.Name);
        Compare("description", before.Description, after.Description);
        Compare("color", before.Color, after.Color);
        Compare("startTime", before.StartTime, after.StartTime);
        Compare("endTime", before.EndTime, after.EndTime);
        Compare("fullDayMinutes", before.FullDayMinutes, after.FullDayMinutes);
        Compare("halfDayMinutes", before.HalfDayMinutes, after.HalfDayMinutes);
        Compare(
            "shortfallAllowanceMinutes",
            before.ShortfallAllowanceMinutes,
            after.ShortfallAllowanceMinutes
        );
        Compare("workingDays", before.WorkingDays, after.WorkingDays);
        Compare("holidaySetIds", before.HolidaySetIds, after.HolidaySetIds);
        if (changes.Count > 0)
        {
            activity.Record(ActivityAction.Updated, shift, new ActivityDetails(changes));
        }

        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(after);
    }

    private static string Format(object value) =>
        value switch
        {
            TimeOnly t => t.ToString("HH:mm", CultureInfo.InvariantCulture),
            IEnumerable<DayOfWeek> days => string.Join(", ", days),
            IEnumerable<Guid> ids => string.Join(", ", ids),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "",
        };
}
