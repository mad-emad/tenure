using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.About;

/// <summary>
/// <c>PUT /api/v1/about/hero-image</c>: an Admin uploads the About page's hero image, or picks a
/// sample in a demo organization (ORG-41, ORG-45).
/// </summary>
public static class ReplaceAboutHeroImage
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/hero-image", Handle)
            .WithName(nameof(ReplaceAboutHeroImage))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AboutResponse>> Handle(
        [FromForm] ImageUpload form,
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var organization = await db.CurrentOrganization.SingleAsync(ct);
        var old = await ImageNameAsync(db, ct);
        var file = await images.ReplaceAsync(
            FileOwnerKind.OrganizationHeroImage,
            organization.Id,
            form.File,
            form.SampleKey,
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            organization,
            new ActivityDetails([new FieldChange("heroImage", old, file.FileName)])
        );
        await images.SaveAsync(ct);
        return TypedResults.Ok(await AboutResponse.ReadAsync(db, ct));
    }

    internal static Task<string?> ImageNameAsync(AppDbContext db, CancellationToken ct) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.OrganizationHeroImage)
            .Select(f => f.FileName)
            .FirstOrDefaultAsync(ct);
}
