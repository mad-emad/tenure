using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Leave.Requests;

public static class GetTeamLeaveCalendar
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetTeamLeaveCalendar))
            .RequireAuthorization(Policies.HasDirectReports);

    internal static async Task<Ok<LeaveCalendar.CalendarResponse>> Handle(
        DateOnly? from,
        DateOnly? to,
        AppDbContext db,
        IWorkCalendar calendar,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var start = from ?? clock.Today;
        var end = to ?? start.AddDays(30);
        if (end < start || end.DayNumber - start.DayNumber >= LeaveRules.MaxRangeDays)
        {
            throw new InvalidRequestException("to", "Choose an ordered range of at most 366 days.");
        }

        var team = access.Scope(db.Set<Employee>(), ListScope.Team, person => person.Id);
        var result = await LeaveCalendar.ReadAsync(
            db,
            calendar,
            team,
            start,
            end,
            includeWaiting: true,
            includeHolidays: true,
            ct
        );
        return TypedResults.Ok(result);
    }
}
