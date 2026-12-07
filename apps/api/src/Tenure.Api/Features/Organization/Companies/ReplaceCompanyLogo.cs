using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary>
/// <c>PUT /api/v1/companies/{id}/logo</c>: an Admin uploads a company's logo, or picks a sample
/// in a demo organization; it replaces the current one (ORG-10, ORG-14).
/// </summary>
public static class ReplaceCompanyLogo
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/{id:guid}/logo", Handle)
            .WithName(nameof(ReplaceCompanyLogo))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<CompanyResponse>> Handle(
        Guid id,
        [FromForm] ImageUpload form,
        AppDbContext db,
        OrganizationImages images,
        OrgClock clock,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var company = await db.RequireAsync<Company>(id, ct);
        var old = await LogoNameAsync(db, id, ct);
        var file = await images.ReplaceAsync(
            FileOwnerKind.CompanyLogo,
            id,
            form.File,
            form.SampleKey,
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            company,
            new ActivityDetails([new FieldChange("logo", old, file.FileName)])
        );
        await images.SaveAsync(ct);
        return TypedResults.Ok((await CompanyResponse.ReadAsync(db, id, clock.Today, ct))!);
    }

    internal static Task<string?> LogoNameAsync(AppDbContext db, Guid id, CancellationToken ct) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.CompanyLogo && f.OwnerId == id)
            .Select(f => f.FileName)
            .FirstOrDefaultAsync(ct);
}
