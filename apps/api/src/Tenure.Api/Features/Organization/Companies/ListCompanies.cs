using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>GET /api/v1/companies</c>: the Admin's paged company list, searched on the name, legal name
/// and identification number, filtered by parent company, with the number of people in each
/// whose employment has not ended (ORG-16).
/// </summary>
public static class ListCompanies
{
    public sealed record Item(
        Guid Id,
        string Name,
        string LegalName,
        string RegistrationNumber,
        CompanyReference? ParentCompany,
        int PeopleCount
    );

    internal static readonly SortKeys<Company> Sorts = new("name")
    {
        ["name"] = c => c.Name,
        ["legalName"] = c => c.LegalName,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListCompanies))
            .WithDescription("`q` searches the company name, legal name and identification number.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        Guid? parentCompanyId,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    ) =>
        TypedResults.Ok(
            await Query(db, paging, parentCompanyId, clock.Today).ToPagedResponseAsync(paging, ct)
        );

    /// <summary>The list's rows, searched, filtered and sorted; the export reads the same (X-51).</summary>
    internal static IQueryable<Item> Query(
        AppDbContext db,
        PagedRequest paging,
        Guid? parentCompanyId,
        DateOnly today
    ) =>
        db.Set<Company>()
            .AsNoTracking()
            .Where(c => parentCompanyId == null || c.ParentCompanyId == parentCompanyId)
            .WhereSearch(paging.Q, c => c.Name, c => c.LegalName, c => c.RegistrationNumber)
            .SortBy(paging.Sort, Sorts)
            .Select(c => new Item(
                c.Id,
                c.Name,
                c.LegalName,
                c.RegistrationNumber,
                db.Set<Company>()
                    .Where(p => p.Id == c.ParentCompanyId)
                    .Select(p => new CompanyReference(p.Id, p.Name))
                    .FirstOrDefault(),
                db.Set<Employee>()
                    .Count(e => e.CompanyId == c.Id && (e.EndDate == null || e.EndDate >= today))
            ));
}
