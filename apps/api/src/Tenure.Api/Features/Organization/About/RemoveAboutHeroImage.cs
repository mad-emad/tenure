using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>DELETE /api/v1/about/hero-image</c>: an Admin removes the hero image (ORG-41).</summary>
public static class RemoveAboutHeroImage
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/hero-image", Handle)
            .WithName(nameof(RemoveAboutHeroImage))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        if (await ReplaceAboutHeroImage.ImageNameAsync(db, ct) is { } old)
        {
            var organization = await db.CurrentOrganization.SingleAsync(ct);
            await images.RemoveAsync(FileOwnerKind.OrganizationHeroImage, organization.Id, ct);
            activity.Record(
                ActivityAction.Updated,
                organization,
                new ActivityDetails([new FieldChange("heroImage", old, null)])
            );
            await images.SaveAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
