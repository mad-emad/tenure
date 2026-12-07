using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Attendance.AttendanceDays;

/// <summary>
/// <c>GET /api/v1/attendance-days</c>: Organization attendance (02-rules/attendance.md ATT-63):
/// every person whose employment overlaps the range, with or without a department, filterable by
/// company, department and person, paged by person, each with their summary. A page costs a fixed
/// number of queries.
/// </summary>
public static class ListAttendanceDays
{
    public sealed record Item(
        Guid EmployeeId,
        string Name,
        string EmployeeNumber,
        string? DepartmentName,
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

    // A class with init members, because EF Core translates filters and sorts on members it set.
    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid CompanyId { get; init; }
        public Guid? DepartmentId { get; init; }
        public string Name { get; init; } = "";
        public string EmployeeNumber { get; init; } = "";
        public string? DepartmentName { get; init; }
        public DateOnly JoiningDate { get; init; }
        public DateOnly? EndDate { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name")
    {
        ["name"] = r => r.Name,
        ["employeeNumber"] = r => r.EmployeeNumber,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListAttendanceDays))
            .WithDescription("`q` searches the person's name and employee number.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<Response>> Handle(
        [AsParameters] PagedRequest paging,
        DateOnly? from,
        DateOnly? to,
        Guid? companyId,
        Guid? departmentId,
        Guid? employeeId,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var requested = AttendanceRules.Requested(from, to, today);
        // A range that starts after today is empty (ATT-60): no employment overlaps it.
        var start = requested.From;
        var end = requested.To < today ? requested.To : today;

        var people = People(db, start, end, companyId, departmentId, employeeId);
        var page = await people
            .WhereSearch(paging.Q, r => r.Name, r => r.EmployeeNumber)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        var periods = await PersonAttendance.ForPeopleAsync(
            db,
            clock,
            [.. page.Items.Select(r => new PersonWindow(r.Id, r.JoiningDate, r.EndDate))],
            requested,
            ct
        );
        var items = page
            .Items.Select(r =>
            {
                var period = periods[r.Id];
                return new Item(
                    r.Id,
                    r.Name,
                    r.EmployeeNumber,
                    r.DepartmentName,
                    period.Range.From,
                    period.Range.To,
                    period.Summary
                );
            })
            .ToList();
        return TypedResults.Ok(
            new Response(items, page.Total, page.Page, page.PageSize, start, end)
        );
    }

    private static IQueryable<Row> People(
        AppDbContext db,
        DateOnly start,
        DateOnly end,
        Guid? companyId,
        Guid? departmentId,
        Guid? employeeId
    )
    {
        var people =
            from e in db.Set<Employee>()
            join d in db.Set<Department>() on e.DepartmentId equals d.Id into departments
            from d in departments.DefaultIfEmpty()
            where start <= end && e.JoiningDate <= end && (e.EndDate == null || e.EndDate >= start)
            select new Row
            {
                Id = e.Id,
                CompanyId = e.CompanyId,
                DepartmentId = e.DepartmentId,
                Name = e.Name,
                EmployeeNumber = e.EmployeeNumber,
                DepartmentName = d.Name,
                JoiningDate = e.JoiningDate,
                EndDate = e.EndDate,
            };
        if (companyId is { } company)
        {
            people = people.Where(r => r.CompanyId == company);
        }

        if (departmentId is { } department)
        {
            people = people.Where(r => r.DepartmentId == department);
        }

        if (employeeId is { } person)
        {
            people = people.Where(r => r.Id == person);
        }

        return people;
    }
}
