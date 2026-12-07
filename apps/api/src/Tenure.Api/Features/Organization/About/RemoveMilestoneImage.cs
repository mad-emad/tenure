using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>DELETE /api/v1/about/milestones/{id}/image</c>: an Admin removes a milestone's image (ORG-42).</summary>
public static class RemoveMilestoneImage
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/milestones/{id:guid}/image", Handle)
            .WithName(nameof(RemoveMilestoneImage))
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
        var milestone = await db.RequireAsync<Milestone>(id, ct);
        if (await ReplaceMilestoneImage.ImageNameAsync(db, id, ct) is { } old)
        {
            await images.RemoveAsync(FileOwnerKind.MilestoneImage, id, ct);
            activity.Record(
                ActivityAction.Updated,
                milestone,
                new ActivityDetails([new FieldChange("image", old, null)])
            );
            await images.SaveAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
