using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Export;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>GET /api/v1/companies/export?format=csv|xlsx</c>: the company list as a file, with the same
/// search, filter and sort as the list and without paging (ORG-16, X-50 to X-55).
/// </summary>
public static class ExportCompanies
{
    private static readonly ExportColumn<ListCompanies.Item>[] Columns =
    [
        new("Name", c => c.Name),
        new("Legal name", c => c.LegalName),
        new("Identification number", c => c.RegistrationNumber),
        new("Parent company", c => c.ParentCompany?.Name),
        new("People", c => c.PeopleCount),
    ];

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/export", Handle)
            .WithName(nameof(ExportCompanies))
            .WithDescription("`q` searches the company name, legal name and identification number.")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<FileContentHttpResult> Handle(
        ExportFormat format,
        [AsParameters] PagedRequest paging,
        Guid? parentCompanyId,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var query = ListCompanies.Query(db, paging, parentCompanyId, today);
        Exporter.EnsureFits(await query.CountAsync(ct));
        var rows = await query.ToListAsync(ct);

        // An export is recorded on the organization, naming the list and the row count (X-55).
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        activity.Record(
            ActivityAction.Exported,
            organization,
            string.Create(CultureInfo.InvariantCulture, $"Companies: {rows.Count} rows")
        );
        await db.SaveChangesAsync(ct);

        return Exporter.Write(
            rows,
            Columns,
            format,
            string.Create(CultureInfo.InvariantCulture, $"companies-{today:yyyy-MM-dd}"),
            clock.Zone
        );
    }
}
