using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Compensation.PayStructures;

/// <summary>
/// <c>GET /api/v1/pay-structures</c>: the Compensation list, for holders of the compensation
/// permission: one row per person whose employment has not ended, with basic salary, gross and net
/// pay (COMP-26). Gross and net come from the one calculation of COMP-31, so the matching rows are
/// computed on the server before they are sorted and paged; one organization's people fit.
/// </summary>
public static class ListPayStructures
{
    public sealed record Item(
        Guid Id,
        string Name,
        string EmployeeNumber,
        string CompanyName,
        string? DepartmentName,
        decimal BasicSalary,
        decimal GrossPay,
        decimal NetPay,
        PayStructureResponse.Actions Can
    );

    private static readonly SortKeys<Item> Sorts = new("name")
    {
        ["name"] = i => i.Name,
        ["basicSalary"] = i => i.BasicSalary,
        ["netPay"] = i => i.NetPay,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListPayStructures))
            .WithDescription("`q` searches the person's name and employee number.")
            .RequireAuthorization(Policies.Compensation);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        Guid? companyId,
        Guid? departmentId,
        AppDbContext db,
        Access access,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var rows = await LoadRowsAsync(db, paging.Q, companyId, departmentId, clock.Today, ct);
        var assignments = (
            await PayData.AssignmentsAsync(db, [.. rows.Select(r => r.Id)], ct)
        ).ToLookup(a => a.EmployeeId);

        var sorted = rows.Select(r => ToItem(r, assignments[r.Id], access))
            .AsQueryable()
            .SortBy(paging.Sort, Sorts)
            .ToList();

        // The paging rule of every list (X-20), applied to the computed rows.
        var offset = (long)(paging.PageNumber - 1) * paging.Size;
        IReadOnlyList<Item> page =
            offset >= sorted.Count ? [] : [.. sorted.Skip((int)offset).Take(paging.Size)];
        return TypedResults.Ok(
            new PagedResponse<Item>(page, sorted.Count, paging.PageNumber, paging.Size)
        );
    }

    private sealed record Row(
        Guid Id,
        string Name,
        string EmployeeNumber,
        string CompanyName,
        string? DepartmentName,
        decimal BasicSalary
    );

    private static Task<List<Row>> LoadRowsAsync(
        AppDbContext db,
        string? q,
        Guid? companyId,
        Guid? departmentId,
        DateOnly today,
        CancellationToken ct
    )
    {
        var people = db.Set<Employee>().Where(e => e.EndDate == null || e.EndDate >= today);
        if (companyId is { } company)
        {
            people = people.Where(e => e.CompanyId == company);
        }

        if (departmentId is { } department)
        {
            people = people.Where(e => e.DepartmentId == department);
        }

        return (
            from e in people.WhereSearch(q, e => e.Name, e => e.EmployeeNumber)
            join p in db.Set<PayStructure>() on e.Id equals p.EmployeeId
            join c in db.Set<Company>() on e.CompanyId equals c.Id
            select new Row(
                e.Id,
                e.Name,
                e.EmployeeNumber,
                c.Name,
                db.Set<Department>()
                    .Where(d => d.Id == e.DepartmentId)
                    .Select(d => d.Name)
                    .FirstOrDefault(),
                p.BasicSalary
            )
        )
            .AsNoTracking()
            .ToListAsync(ct);
    }

    private static Item ToItem(Row row, IEnumerable<PayData.Assignment> assignments, Access access)
    {
        var figures = CompensationRules.Figures(row.BasicSalary, assignments.Select(a => a.Input));
        return new Item(
            row.Id,
            row.Name,
            row.EmployeeNumber,
            row.CompanyName,
            row.DepartmentName,
            row.BasicSalary,
            figures.GrossPay,
            figures.NetPay,
            new PayStructureResponse.Actions(!access.IsSelf(row.Id))
        );
    }
}
