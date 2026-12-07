using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Organization.About;

/// <summary>
/// <c>PUT /api/v1/about/board-members/{id}/picture</c>: an Admin uploads a board member's picture, or picks
/// a sample in a demo organization (ORG-43, ORG-45).
/// </summary>
public static class ReplaceBoardMemberPicture
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/board-members/{id:guid}/picture", Handle)
            .WithName(nameof(ReplaceBoardMemberPicture))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<BoardMemberResponse>> Handle(
        Guid id,
        [FromForm] ImageUpload form,
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var member = await db.RequireAsync<BoardMember>(id, ct);
        var old = await PictureNameAsync(db, id, ct);
        var file = await images.ReplaceAsync(
            FileOwnerKind.BoardMemberPicture,
            id,
            form.File,
            form.SampleKey,
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            member,
            new ActivityDetails([new FieldChange("picture", old, file.FileName)])
        );
        await images.SaveAsync(ct);
        return TypedResults.Ok(BoardMemberResponse.From(member, file.Id));
    }

    internal static Task<string?> PictureNameAsync(
        AppDbContext db,
        Guid id,
        CancellationToken ct
    ) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.BoardMemberPicture && f.OwnerId == id)
            .Select(f => f.FileName)
            .FirstOrDefaultAsync(ct);
}
