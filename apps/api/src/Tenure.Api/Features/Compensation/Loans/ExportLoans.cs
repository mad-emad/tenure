using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Export;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Compensation.Domain;

namespace Tenure.Api.Features.Compensation.Loans;

/// <summary>
/// <c>GET /api/v1/loans/export?format=csv|xlsx</c>: the Organization loan list as a file, with the
/// same search, filters, sort and scope as the list and without paging (LOAN-21, X-50 to X-55,
/// 04-security.md SEC-56).
/// </summary>
public static class ExportLoans
{
    // "Submitted on" and "Decided on" are the organization-local dates of their instants (X-06).
    private static ExportColumn<LoanList.Item>[] Columns(OrgClock clock) =>
        [
            new("Employee", l => l.Employee.Name),
            new("Employee number", l => l.Employee.EmployeeNumber),
            new("Loan type", l => l.LoanTypeName),
            new("Amount", l => l.Amount),
            new("Status", l => l.Status),
            new("Submitted on", l => clock.ToLocalDate(l.SubmittedAt)),
            new("Decided on", l => l.DecidedAt is { } at ? clock.ToLocalDate(at) : null),
            new("Paid out on", l => l.PaidOutOn),
            new("Completed on", l => l.CompletedOn),
        ];

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/export", Handle)
            .WithName(nameof(ExportLoans))
            .WithDescription(LoanList.Description)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<FileContentHttpResult> Handle(
        ExportFormat format,
        [AsParameters] PagedRequest paging,
        LoanStatus? status,
        Guid? loanTypeId,
        Guid? employeeId,
        AppDbContext db,
        Access access,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var scoped = access.Scope(db.Set<Loan>(), ListScope.Everyone, l => l.EmployeeId);
        var query = LoanList.Query(
            db,
            scoped,
            new LoanList.Filters(status, loanTypeId, employeeId),
            paging
        );
        Exporter.EnsureFits(await query.CountAsync(ct));
        var rows = (await query.ToListAsync(ct)).Select(r => LoanList.ToItem(access, r)).ToList();

        // An export is recorded on the organization, naming the list and the row count (X-55, D77).
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        activity.Record(
            ActivityAction.Exported,
            organization,
            string.Create(CultureInfo.InvariantCulture, $"Loans: {rows.Count} rows")
        );
        await db.SaveChangesAsync(ct);

        var today = clock.Today;
        return Exporter.Write(
            rows,
            Columns(clock),
            format,
            string.Create(CultureInfo.InvariantCulture, $"loans-{today:yyyy-MM-dd}"),
            clock.Zone
        );
    }
}
