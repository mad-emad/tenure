using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>A company's parent, by id and name.</summary>
public sealed record CompanyReference(Guid Id, string Name);

/// <summary>
/// The full company record, which only Admins read (ORG-14): every field of ORG-10, the logo and
/// the number of people whose employment has not ended (ORG-16).
/// </summary>
public sealed record CompanyResponse(
    Guid Id,
    string Name,
    string LegalName,
    string RegistrationNumber,
    CompanyReference? ParentCompany,
    DateOnly? EstablishedOn,
    string BusinessType,
    string Sector,
    string BusinessDescription,
    string Country,
    string Region,
    string City,
    string Address,
    string PostalCode,
    string? LogoUrl,
    int PeopleCount
)
{
    /// <summary>Reads one company, or null when it is not in this organization.</summary>
    public static async Task<CompanyResponse?> ReadAsync(
        AppDbContext db,
        Guid id,
        DateOnly today,
        CancellationToken ct
    ) =>
        await db.Set<Company>()
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CompanyResponse(
                c.Id,
                c.Name,
                c.LegalName,
                c.RegistrationNumber,
                db.Set<Company>()
                    .Where(p => p.Id == c.ParentCompanyId)
                    .Select(p => new CompanyReference(p.Id, p.Name))
                    .FirstOrDefault(),
                c.EstablishedOn,
                c.BusinessType,
                c.Sector,
                c.BusinessDescription,
                c.Country,
                c.Region,
                c.City,
                c.Address,
                c.PostalCode,
                db.Set<StoredFile>()
                    .Where(f => f.OwnerKind == FileOwnerKind.CompanyLogo && f.OwnerId == c.Id)
                    .Select(f => "/api/v1/files/" + f.Id)
                    .FirstOrDefault(),
                db.Set<Employee>()
                    .Count(e => e.CompanyId == c.Id && (e.EndDate == null || e.EndDate >= today))
            ))
            .SingleOrDefaultAsync(ct);
}
