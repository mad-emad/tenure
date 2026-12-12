using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Dashboard;

/// <summary>
/// <c>GET /api/v1/team/overview</c>: one row per direct report with today's label and, within 30
/// days, their last day (02-rules/dashboard-and-activity.md DASH-31). Only direct reports whose
/// employment has not ended; nothing beyond the directory card and today's label (DASH-35).
/// </summary>
public static class GetTeamOverview
{
    public sealed record Member(PersonCard Person, TeamDay Today, DateOnly? LeavingOn);

    public sealed record Response(DateOnly Today, IReadOnlyList<Member> Members);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(GetTeamOverview))
            .RequireAuthorization(Policies.HasDirectReports);

    internal static async Task<Ok<Response>> Handle(
        AppDbContext db,
        Access access,
        IWorkCalendar calendar,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var team = await access
            .Scope(db.Set<Employee>().AsNoTracking(), ListScope.Team, e => e.Id)
            .Select(e => new { e.Id, e.EndDate })
            .ToListAsync(ct);
        var ids = team.Select(e => e.Id).ToList();

        var leave = (
            await (
                from day in db.Set<LeaveRequestDay>().AsNoTracking()
                join request in db.Set<LeaveRequest>() on day.LeaveRequestId equals request.Id
                where
                    ids.Contains(day.EmployeeId)
                    && day.IsActive
                    && day.Date == today
                    && request.Status == LeaveRequestStatus.Approved
                select new { day.EmployeeId, day.Half }
            ).ToListAsync(ct)
        ).ToLookup(x => x.EmployeeId, x => x.Half);

        var punches = (
            await (
                from day in db.Set<AttendanceDay>().AsNoTracking()
                join punch in db.Set<AttendancePunch>() on day.Id equals punch.AttendanceDayId
                where ids.Contains(day.EmployeeId) && day.Date == today
                orderby punch.OccurredAt, punch.Id
                select new { day.EmployeeId, punch.Kind }
            ).ToListAsync(ct)
        ).ToLookup(x => x.EmployeeId, x => x.Kind);

        var cards = await DashboardPeople.CardsAsync(db, ids, ct);
        List<Member> members = [];
        foreach (var person in team)
        {
            var days = await calendar.GetDaysAsync(person.Id, today, today, ct);
            var kind = days.Count > 0 ? days[0].Kind : WorkDayKind.Weekend;
            members.Add(
                new Member(
                    cards[person.Id],
                    DashboardRules.TodayOf(kind, [.. leave[person.Id]], [.. punches[person.Id]]),
                    DashboardRules.LeavingOn(person.EndDate, today)
                )
            );
        }

        return TypedResults.Ok(
            new Response(
                today,
                [.. members.OrderBy(m => m.Person.Name, StringComparer.OrdinalIgnoreCase)]
            )
        );
    }
}
