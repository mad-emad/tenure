using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.Settings;

/// <summary>
/// <c>PUT /api/v1/organization/logo</c>: an Admin uploads the logo, or picks a sample in a demo
/// organization; it replaces the current one (ORG-06, ORG-07).
/// </summary>
public static class ReplaceOrganizationLogo
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/logo", Handle)
            .WithName(nameof(ReplaceOrganizationLogo))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<OrganizationSettingsResponse>> Handle(
        [FromForm] ImageUpload form,
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        var old = await LogoNameAsync(db, ct);
        var file = await images.ReplaceAsync(
            FileOwnerKind.OrganizationLogo,
            organization.Id,
            form.File,
            form.SampleKey,
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            organization,
            new ActivityDetails([new FieldChange("logo", old, file.FileName)])
        );
        await images.SaveAsync(ct);
        return TypedResults.Ok(await GetOrganizationSettings.ReadAsync(db, ct));
    }

    internal static Task<string?> LogoNameAsync(AppDbContext db, CancellationToken ct) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.OrganizationLogo)
            .Select(f => f.FileName)
            .FirstOrDefaultAsync(ct);
}
