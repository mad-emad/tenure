using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Announcements.Domain;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.Leave.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>DELETE /api/v1/companies/{id}</c>: an Admin deletes a company nothing refers to (ORG-12,
/// X-32), never the last one (ORG-13). Its logo and its comments go with it (DM-102, DM-111).
/// </summary>
public static class DeleteCompany
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}", Handle)
            .WithName(nameof(DeleteCompany))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Guid id,
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var company = await db.RequireAsync<Company>(id, ct);

        // The last company is refused before anything else, "even when nobody belongs to it" (ORG-13).
        if (!await db.Set<Company>().AnyAsync(c => c.Id != id, ct))
        {
            throw new DomainException(OrganizationErrors.LastCompany);
        }

        // Audiences are arrays without foreign keys (DM-23), so for them this count is the only guard.
        var references = EntityReferences.Of(
            ("Employee", await db.Set<Employee>().CountAsync(e => e.CompanyId == id, ct)),
            ("Company", await db.Set<Company>().CountAsync(c => c.ParentCompanyId == id, ct)),
            ("JobOffer", await db.Set<JobOffer>().CountAsync(o => o.CompanyId == id, ct)),
            (
                "LeavePolicy",
                await db.Set<LeavePolicy>()
                    .CountAsync(
                        p => p.AudienceScope == AudienceScope.Company && p.AudienceIds.Contains(id),
                        ct
                    )
            ),
            (
                "Announcement",
                await db.Set<Announcement>()
                    .CountAsync(
                        a => a.AudienceScope == AudienceScope.Company && a.AudienceIds.Contains(id),
                        ct
                    )
            )
        );
        if (references.Count > 0)
        {
            throw DomainException.InUse(references);
        }

        await images.RemoveAsync(FileOwnerKind.CompanyLogo, id, ct);
        db.Remove(company);
        activity.Record(ActivityAction.Deleted, company);
        await images.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}
