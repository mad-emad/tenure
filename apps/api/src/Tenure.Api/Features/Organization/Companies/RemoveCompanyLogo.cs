using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.Companies;

/// <summary><c>DELETE /api/v1/companies/{id}/logo</c>: an Admin removes a company's logo (ORG-10).</summary>
public static class RemoveCompanyLogo
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/{id:guid}/logo", Handle)
            .WithName(nameof(RemoveCompanyLogo))
            .ProducesProblem(StatusCodes.Status404NotFound)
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
        if (await ReplaceCompanyLogo.LogoNameAsync(db, id, ct) is { } old)
        {
            await images.RemoveAsync(FileOwnerKind.CompanyLogo, id, ct);
            activity.Record(
                ActivityAction.Updated,
                company,
                new ActivityDetails([new FieldChange("logo", old, null)])
            );
            await images.SaveAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
