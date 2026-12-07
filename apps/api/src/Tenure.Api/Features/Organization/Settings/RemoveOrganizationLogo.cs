using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Organization.Settings;

/// <summary>
/// <c>DELETE /api/v1/organization/logo</c>: an Admin removes the logo; the interface then shows
/// the organization's name (ORG-06).
/// </summary>
public static class RemoveOrganizationLogo
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/logo", Handle)
            .WithName(nameof(RemoveOrganizationLogo))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var old = await ReplaceOrganizationLogo.LogoNameAsync(db, ct);
        if (old is not null)
        {
            var organization = await db.CurrentOrganization.SingleAsync(ct);
            await images.RemoveAsync(FileOwnerKind.OrganizationLogo, organization.Id, ct);
            activity.Record(
                ActivityAction.Updated,
                organization,
                new ActivityDetails([new FieldChange("logo", old, null)])
            );
            await images.SaveAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
