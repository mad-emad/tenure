using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>
/// <c>POST /api/v1/about/board-members</c>: an Admin adds a board member, a display entry that is
/// not a person record (ORG-40, ORG-43).
/// </summary>
public static class CreateBoardMember
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/board-members", Handle)
            .WithName(nameof(CreateBoardMember))
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Created<BoardMemberResponse>> Handle(
        BoardMemberRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var member = new BoardMember(request.Name, request.Role);
        db.Add(member);
        activity.Record(ActivityAction.Created, member);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created(
            $"/api/v1/about/board-members/{member.Id}",
            BoardMemberResponse.From(member, null)
        );
    }
}
