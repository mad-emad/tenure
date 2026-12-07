using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Attendance.CheckIns;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>
/// <c>GET /api/v1/team/attendance-days</c>: My team attendance (02-rules/attendance.md ATT-62):
/// each direct report's state today and their summary over the range, read-only. The days of one
/// report are read with <c>GET /api/v1/attendance-days/{employeeId}</c>.
/// </summary>
public static class ListTeamAttendanceDays
{
    public sealed record Item(
        Guid EmployeeId,
        string Name,
        string EmployeeNumber,
        TodayResponse Today,
        DateOnly From,
        DateOnly To,
        AttendanceSummary Summary
    );

    public sealed record Response(
        IReadOnlyList<Item> Items,
        int Total,
        int Page,
        int PageSize,
        DateOnly From,
        DateOnly To
    );

    private static readonly SortKeys<Employee> Sorts = new("name")
    {
        ["name"] = e => e.Name,
        ["employeeNumber"] = e => e.EmployeeNumber,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListTeamAttendanceDays))
            .WithDescription("`q` searches the person's name and employee number.")
            .RequireAuthorization(Policies.HasDirectReports);

    internal static async Task<Ok<Response>> Handle(
        [AsParameters] PagedRequest paging,
        DateOnly? from,
        DateOnly? to,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var requested = AttendanceRules.Requested(from, to, today);
        // A range that starts after today is empty (ATT-60): every report, with no days.
        var range = new DateRange(requested.From, requested.To < today ? requested.To : today);

        var page = await access
            .Scope(db.Set<Employee>().AsNoTracking(), ListScope.Team, e => e.Id)
            .WhereSearch(paging.Q, e => e.Name, e => e.EmployeeNumber)
            .SortBy(paging.Sort, Sorts)
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.EmployeeNumber,
                e.JoiningDate,
                e.EndDate,
            })
            .ToPagedResponseAsync(paging, ct);

        var periods = await PersonAttendance.ForPeopleAsync(
            db,
            clock,
            [.. page.Items.Select(e => new PersonWindow(e.Id, e.JoiningDate, e.EndDate))],
            requested,
            ct
        );
        var items = page
            .Items.Select(e =>
            {
                var period = periods[e.Id];
                return new Item(
                    e.Id,
                    e.Name,
                    e.EmployeeNumber,
                    TodayResponse.For(period.Data, e.Id, period.CurrentWorkDate, clock),
                    period.Range.From,
                    period.Range.To,
                    period.Summary
                );
            })
            .ToList();
        return TypedResults.Ok(
            new Response(items, page.Total, page.Page, page.PageSize, range.From, range.To)
        );
    }
}
