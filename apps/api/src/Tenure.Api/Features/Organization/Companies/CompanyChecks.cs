using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>The checks adding and editing a company share (ORG-10, ORG-11).</summary>
internal static class CompanyChecks
{
    /// <summary>
    /// The name is free (ignoring case, X-82), the date of establishment is not after today, and
    /// the parent is a company of this organization that does not close a loop (ORG-11).
    /// </summary>
    public static async Task EnsureValidAsync(
        AppDbContext db,
        Guid self,
        CompanyDetails details,
        DateOnly today,
        CancellationToken ct
    )
    {
        if (details.EstablishedOn > today)
        {
            throw new InvalidRequestException(
                "establishedOn",
                "The date of establishment cannot be after today."
            );
        }

        // The column's collation makes this comparison case-insensitive, like the unique index.
        if (await db.Set<Company>().AnyAsync(c => c.Id != self && c.Name == details.Name, ct))
        {
            throw DomainException.Taken("name");
        }

        if (details.ParentCompanyId is not { } parentId)
        {
            return;
        }

        await db.RequireReferenceAsync<Company>(parentId, "parentCompanyId", ct);
        var parentOf = await db.Set<Company>()
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => c.ParentCompanyId, ct);
        if (Hierarchy.WouldCycle(self, parentId, parentOf))
        {
            throw new DomainException(OrganizationErrors.HierarchyCycle);
        }
    }
}
