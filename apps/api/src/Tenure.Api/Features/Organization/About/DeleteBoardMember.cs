using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>
/// <c>DELETE /api/v1/about/board-members/{id}</c>: an Admin deletes a board member and their
/// picture; nothing refers to them (ORG-44, X-31).
/// </summary>
public static class DeleteBoardMember
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapDelete("/board-members/{id:guid}", Handle)
            .WithName(nameof(DeleteBoardMember))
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
        await images.RemoveAsync(FileOwnerKind.BoardMemberPicture, id, ct);
        db.Remove(member);
        activity.Record(ActivityAction.Deleted, member);
        await images.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}
