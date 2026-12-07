using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary><c>PUT /api/v1/about/board-members/{id}</c>: an Admin edits a board member (ORG-43).</summary>
public static class UpdateBoardMember
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/board-members/{id:guid}", Handle)
            .WithName(nameof(UpdateBoardMember))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<BoardMemberResponse>> Handle(
        Guid id,
        BoardMemberRequest request,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var member = await db.RequireAsync<BoardMember>(id, ct);
        List<FieldChange> changes = [];
        if (!string.Equals(member.Name, request.Name, StringComparison.Ordinal))
        {
            changes.Add(new FieldChange("name", member.Name, request.Name));
        }

        if (member.Role != request.Role)
        {
            changes.Add(new FieldChange("role", member.Role.ToString(), request.Role.ToString()));
        }

        if (changes.Count > 0)
        {
            member.Change(request.Name, request.Role);
            activity.Record(ActivityAction.Updated, member, new ActivityDetails(changes));
            await db.SaveChangesAsync(ct);
        }

        var picture = await db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.BoardMemberPicture && f.OwnerId == id)
            .Select(f => (Guid?)f.Id)
            .FirstOrDefaultAsync(ct);
        return TypedResults.Ok(BoardMemberResponse.From(member, picture));
    }
}
