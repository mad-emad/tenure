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
/// <c>PUT /api/v1/about/milestones/{id}/image</c>: an Admin uploads a milestone's image, or picks a
/// sample in a demo organization (ORG-42, ORG-45).
/// </summary>
public static class ReplaceMilestoneImage
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("/milestones/{id:guid}/image", Handle)
            .WithName(nameof(ReplaceMilestoneImage))
            .AcceptsUpload()
            .DisableAntiforgery()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<MilestoneResponse>> Handle(
        Guid id,
        [FromForm] ImageUpload form,
        AppDbContext db,
        OrganizationImages images,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var milestone = await db.RequireAsync<Milestone>(id, ct);
        var old = await ImageNameAsync(db, id, ct);
        var file = await images.ReplaceAsync(
            FileOwnerKind.MilestoneImage,
            id,
            form.File,
            form.SampleKey,
            ct
        );
        activity.Record(
            ActivityAction.Updated,
            milestone,
            new ActivityDetails([new FieldChange("image", old, file.FileName)])
        );
        await images.SaveAsync(ct);
        return TypedResults.Ok(MilestoneResponse.From(milestone, file.Id));
    }

    internal static Task<string?> ImageNameAsync(AppDbContext db, Guid id, CancellationToken ct) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.MilestoneImage && f.OwnerId == id)
            .Select(f => f.FileName)
            .FirstOrDefaultAsync(ct);
}
