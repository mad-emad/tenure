using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Exits.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Exits.Requests;

/// <summary>
/// <c>GET /api/v1/exits</c>: paged Admin exit list with server-computed tabs, kind/company/
/// department filters, search on employee name and number, and sort by last working day or
/// submitted date (EXIT-31, EXIT-32).
/// </summary>
public static class ListExits
{
    public sealed record Filter(ExitTab? Tab, ExitKind? Kind, Guid? CompanyId, Guid? DepartmentId);

    public sealed record Item(
        Guid Id,
        ExitEmployeeRef Employee,
        ExitNamedRef FiledBy,
        ExitKind Kind,
        DateOnly LastWorkingDate,
        ExitRequestStatus Status,
        ExitTab Tab,
        DateTimeOffset SubmittedAt,
        DateTimeOffset? DecidedAt,
        bool ApprovedAutomatically,
        bool LastDayPassed
    );

    internal sealed record Row
    {
        public required Guid Id { get; init; }
        public required Guid EmployeeId { get; init; }
        public required string EmployeeName { get; init; }
        public required string EmployeeNumber { get; init; }
        public required string JobTitle { get; init; }
        public required Guid CompanyId { get; init; }
        public required string CompanyName { get; init; }
        public required Guid? DepartmentId { get; init; }
        public required string? DepartmentName { get; init; }
        public required DateOnly? EndDate { get; init; }
        public required Guid FiledById { get; init; }
        public required string FiledByName { get; init; }
        public required ExitKind Kind { get; init; }
        public required DateOnly LastWorkingDate { get; init; }
        public required ExitRequestStatus Status { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
        public required DateTimeOffset? DecidedAt { get; init; }
        public required Guid? DecidedBy { get; init; }
    }

    private static readonly SortKeys<Row> AscDefault = new("lastWorkingDate")
    {
        ["lastWorkingDate"] = r => r.LastWorkingDate,
        ["submittedAt"] = r => r.CreatedAt,
    };

    private static readonly SortKeys<Row> DescDefault = new("-lastWorkingDate")
    {
        ["lastWorkingDate"] = r => r.LastWorkingDate,
        ["submittedAt"] = r => r.CreatedAt,
    };

    private static readonly SortKeys<Row> SubmittedDefault = new("-submittedAt")
    {
        ["lastWorkingDate"] = r => r.LastWorkingDate,
        ["submittedAt"] = r => r.CreatedAt,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListExits))
            .WithDescription(
                "`q` searches employee name and number. `sort` accepts `lastWorkingDate` or `submittedAt`."
            )
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] Filter filter,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var query = BuildBaseQuery(db, filter.Kind, filter.CompanyId, filter.DepartmentId)
            .WhereSearch(paging.Q, r => r.EmployeeName, r => r.EmployeeNumber);

        if (filter.Tab is { } tab)
        {
            query = ApplyTabFilter(query, tab, today);
        }

        var sorts = filter.Tab switch
        {
            ExitTab.Exited => DescDefault,
            ExitTab.Rejected => SubmittedDefault,
            _ => AscDefault,
        };
        var page = await query.SortBy(paging.Sort, sorts).ToPagedResponseAsync(paging, ct);
        var items = page.Items.Select(r => ToItem(r, today)).ToList();
        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }

    internal static IQueryable<Row> BuildBaseQuery(
        AppDbContext db,
        ExitKind? kind,
        Guid? companyId,
        Guid? departmentId
    )
    {
        var query =
            from exit in db.Set<ExitRequest>().AsNoTracking()
            join employee in db.Set<Employee>().AsNoTracking() on exit.EmployeeId equals employee.Id
            join company in db.Set<Company>().AsNoTracking() on employee.CompanyId equals company.Id
            join department in db.Set<Department>().AsNoTracking()
                on employee.DepartmentId equals department.Id
                into departments
            from department in departments.DefaultIfEmpty()
            join filer in db.Set<Employee>().AsNoTracking() on exit.FiledById equals filer.Id
            select new Row
            {
                Id = exit.Id,
                EmployeeId = employee.Id,
                EmployeeName = employee.Name,
                EmployeeNumber = employee.EmployeeNumber,
                JobTitle = employee.JobTitle,
                CompanyId = employee.CompanyId,
                CompanyName = company.Name,
                DepartmentId = employee.DepartmentId,
                DepartmentName = department != null ? department.Name : null,
                EndDate = employee.EndDate,
                FiledById = filer.Id,
                FiledByName = filer.Name,
                Kind = exit.Kind,
                LastWorkingDate = exit.LastWorkingDate,
                Status = exit.Status,
                CreatedAt = exit.CreatedAt,
                DecidedAt = exit.DecidedAt,
                DecidedBy = exit.DecidedBy,
            };

        if (kind is { } k)
        {
            query = query.Where(r => r.Kind == k);
        }

        if (companyId is { } c)
        {
            query = query.Where(r => r.CompanyId == c);
        }

        if (departmentId is { } d)
        {
            query = query.Where(r => r.DepartmentId == d);
        }

        return query;
    }

    internal static IQueryable<Row> ApplyTabFilter(
        IQueryable<Row> query,
        ExitTab tab,
        DateOnly today
    ) =>
        tab switch
        {
            ExitTab.Waiting => query.Where(r => r.Status == ExitRequestStatus.Waiting),
            ExitTab.InExitProcess => query.Where(r =>
                r.Status == ExitRequestStatus.Approved && r.LastWorkingDate >= today
            ),
            ExitTab.Exited => query.Where(r =>
                r.Status == ExitRequestStatus.Approved && r.LastWorkingDate < today
            ),
            ExitTab.Rejected => query.Where(r => r.Status == ExitRequestStatus.Rejected),
            _ => query.Where(_ => false),
        };

    private static Item ToItem(Row r, DateOnly today) =>
        new(
            r.Id,
            new ExitEmployeeRef(
                r.EmployeeId,
                r.EmployeeName,
                r.EmployeeNumber,
                r.JobTitle,
                r.CompanyName,
                r.DepartmentName,
                r.EndDate
            ),
            new ExitNamedRef(r.FiledById, r.FiledByName),
            r.Kind,
            r.LastWorkingDate,
            r.Status,
            ExitsRules.TabOf(r.Status, r.LastWorkingDate, today),
            r.CreatedAt,
            r.DecidedAt,
            r.Status == ExitRequestStatus.Approved
                && r.DecidedAt is not null
                && r.DecidedBy is null,
            r.Status == ExitRequestStatus.Waiting && r.LastWorkingDate < today
        );
}
