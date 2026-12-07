using System.Globalization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>PUT /api/v1/companies/{id}</c>: an Admin edits a company. The name stays unique and the
/// parent may not close a loop (ORG-10, ORG-11, ORG-14).
/// </summary>
public static class UpdateCompany
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}", Handle)
            .WithName(nameof(UpdateCompany))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<CompanyResponse>> Handle(
        Guid id,
        CompanyRequest request,
        AppDbContext db,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var company = await db.RequireAsync<Company>(id, ct);
        var details = request.ToDetails();
        await CompanyChecks.EnsureValidAsync(db, id, details, clock.Today, ct);

        var changes = await ChangesAsync(db, company.Details, details, ct);
        if (changes.Count > 0)
        {
            company.Change(details);
            activity.Record(ActivityAction.Updated, company, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        return TypedResults.Ok((await CompanyResponse.ReadAsync(db, id, clock.Today, ct))!);
    }

    // One from/to pair per changed field (ACT-01); the parent is written by name.
    private static async Task<List<FieldChange>> ChangesAsync(
        AppDbContext db,
        CompanyDetails before,
        CompanyDetails after,
        CancellationToken ct
    )
    {
        List<FieldChange> changes = [];
        void Text(string field, string from, string to)
        {
            if (!string.Equals(from, to, StringComparison.Ordinal))
            {
                changes.Add(new FieldChange(field, from, to));
            }
        }

        Text("name", before.Name, after.Name);
        Text("legalName", before.LegalName, after.LegalName);
        Text("registrationNumber", before.RegistrationNumber, after.RegistrationNumber);
        if (before.ParentCompanyId != after.ParentCompanyId)
        {
            var names = await db.Set<Company>()
                .AsNoTracking()
                .Where(c => c.Id == before.ParentCompanyId || c.Id == after.ParentCompanyId)
                .ToDictionaryAsync(c => c.Id, c => c.Name, ct);
            changes.Add(
                new FieldChange(
                    "parentCompany",
                    before.ParentCompanyId is { } from ? names.GetValueOrDefault(from) : null,
                    after.ParentCompanyId is { } to ? names.GetValueOrDefault(to) : null
                )
            );
        }

        if (before.EstablishedOn != after.EstablishedOn)
        {
            changes.Add(
                new FieldChange(
                    "establishedOn",
                    before.EstablishedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    after.EstablishedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                )
            );
        }

        Text("businessType", before.BusinessType, after.BusinessType);
        Text("sector", before.Sector, after.Sector);
        Text("businessDescription", before.BusinessDescription, after.BusinessDescription);
        Text("country", before.Country, after.Country);
        Text("region", before.Region, after.Region);
        Text("city", before.City, after.City);
        Text("address", before.Address, after.Address);
        Text("postalCode", before.PostalCode, after.PostalCode);
        return changes;
    }
}
