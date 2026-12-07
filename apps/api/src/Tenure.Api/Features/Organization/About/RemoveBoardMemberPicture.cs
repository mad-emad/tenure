using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>DELETE /api/v1/about/board-members/{id}/picture</c>: an Admin removes a board member's picture (ORG-43).</summary>
public static class RemoveBoardMemberPicture
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/board-members/{id:guid}/picture", Handle)
            .WithName(nameof(RemoveBoardMemberPicture))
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
        var member = await db.RequireAsync<BoardMember>(id, ct);
        if (await ReplaceBoardMemberPicture.PictureNameAsync(db, id, ct) is { } old)
        {
            await images.RemoveAsync(FileOwnerKind.BoardMemberPicture, id, ct);
            activity.Record(
                ActivityAction.Updated,
                member,
                new ActivityDetails([new FieldChange("picture", old, null)])
            );
            await images.SaveAsync(ct);
        }

        return TypedResults.NoContent();
    }
}
