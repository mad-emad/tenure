using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>
/// <c>GET /api/v1/attendance-days/{employeeId}</c>: a person's days, summary and current shift,
/// for the person, their manager (read-only) or an Admin (04-security.md, 02-rules/attendance.md
/// ATT-60, ATT-62, SHF-07). <c>can.edit</c> tells an Admin whether they may edit these punches.
/// </summary>
public static class GetPersonAttendance
{
    public sealed record Can(bool Edit);

    public sealed record Response(
        Guid EmployeeId,
        string Name,
        string EmployeeNumber,
        DateOnly From,
        DateOnly To,
        DateOnly CurrentWorkDate,
        IReadOnlyList<DayResponse> Days,
        AttendanceSummary Summary,
        CurrentShiftResponse? Shift,
        Can Can
    );

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/{employeeId:guid}", Handle)
            .WithName(nameof(GetPersonAttendance))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<Ok<Response>> Handle(
        Guid employeeId,
        DateOnly? from,
        DateOnly? to,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var person = await db.RequireAsync<Employee>(employeeId, ct);
        if (
            !access.IsSelf(employeeId)
            && !access.IsAdmin
            && !await access.IsManagerOfAsync(employeeId, ct)
        )
        {
            throw new DomainException(CommonErrors.Forbidden);
        }

        var view = await PersonAttendance.LoadAsync(db, clock, employeeId, from, to, ct);
        return TypedResults.Ok(
            new Response(
                person.Id,
                person.Name,
                person.EmployeeNumber,
                view.Range.From,
                view.Range.To,
                view.CurrentWorkDate,
                view.Days,
                view.Summary,
                view.Shift,
                new Can(access.IsAdmin && !access.IsSelf(employeeId))
            )
        );
    }
}
