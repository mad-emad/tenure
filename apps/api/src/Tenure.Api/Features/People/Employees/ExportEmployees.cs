using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Export;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People.Employees;

/// <summary>
/// <c>GET /api/v1/employees/export</c>: the people list as CSV or Excel, with the list's filters,
/// search and sort and no paging (X-50 to X-55, PPL-61). The basic salary column is added only
/// for a caller who holds the compensation permission (X-55).
/// </summary>
public static class ExportEmployees
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/export", Handle)
            .WithName(nameof(ExportEmployees))
            .WithDescription(
                "`q` searches the full name, employee number, job title and work email, as the "
                    + "people list does; the filters and `sort` are the list's too."
            )
            .Produces<byte[]>(StatusCodes.Status200OK, "text/csv")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<FileContentHttpResult> Handle(
        [AsParameters] PagedRequest paging,
        ExportFormat format,
        [FromQuery] Guid? companyId,
        [FromQuery] Guid? departmentId,
        [FromQuery, MaxLength(3)] LifecycleState[]? state,
        [FromQuery] AccountKind? accountKind,
        AppDbContext db,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var matching = ListEmployees
            .Matching(db, paging, companyId, departmentId, state, accountKind, today)
            .SortBy(paging.Sort, ListEmployees.Sorts);
        Exporter.EnsureFits(await matching.CountAsync(ct));
        var rows = await matching.ToListAsync(ct);

        var withPay = access.HasCompensationPermission;
        var salaries = withPay
            ? await db.Set<PayStructure>()
                .Where(p => rows.Select(r => r.Id).Contains(p.EmployeeId))
                .ToDictionaryAsync(p => p.EmployeeId, p => p.BasicSalary, ct)
            : [];

        var now = clock.Now;
        var items = rows.Select(r => (Row: r, Item: ListEmployees.ToItem(r, today, now))).ToList();
        List<ExportColumn<(EmployeeRow Row, ListEmployees.Item Item)>> columns =
        [
            new("Full name", x => x.Item.Name),
            new("Employee number", x => x.Item.EmployeeNumber),
            new("Job title", x => x.Item.JobTitle),
            new("Company", x => x.Item.CompanyName),
            new("Department", x => x.Item.DepartmentName),
            new("Reporting manager", x => x.Item.ReportingManagerName),
            new("Lifecycle state", x => x.Item.State),
            new("Leaving on", x => x.Item.LeavingOn),
            new("Access suspended", x => x.Item.AccessSuspended ? "Yes" : "No"),
            new("Account kind", x => x.Item.AccountKind),
            new("Invitation state", x => x.Item.InvitationState),
        ];
        if (withPay)
        {
            columns.Add(new("Basic salary", x => salaries.GetValueOrDefault(x.Row.Id)));
        }

        var organization = await db.CurrentOrganization.SingleAsync(ct);
        activity.Record(
            ActivityAction.Exported,
            organization,
            string.Create(CultureInfo.InvariantCulture, $"Employees: {rows.Count} rows")
        );
        await db.SaveChangesAsync(ct);

        return Exporter.Write(
            items,
            columns,
            format,
            $"employees-{PeopleFormat.Date(today)}",
            clock.Zone
        );
    }
}
