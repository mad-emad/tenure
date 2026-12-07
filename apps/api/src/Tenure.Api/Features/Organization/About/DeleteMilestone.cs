using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>
/// <c>DELETE /api/v1/about/milestones/{id}</c>: an Admin deletes a milestone and its image;
/// nothing refers to it (ORG-44, X-31).
/// </summary>
public static class DeleteMilestone
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/milestones/{id:guid}", Handle)
            .WithName(nameof(DeleteMilestone))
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
        await images.RemoveAsync(FileOwnerKind.MilestoneImage, id, ct);
        db.Remove(milestone);
        activity.Record(ActivityAction.Deleted, milestone);
        await images.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}
