using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>POST /api/v1/assets/{id}/dispose</c>: marks an asset Disposed (final), auto-returning it if
/// held (02-rules/assets.md AST-26, AST-27).
/// </summary>
public static class DisposeAsset
{
    public sealed record Request
    {
        [StringLength(AssetHistoryEntry.NoteMaxLength)]
        public string? Note
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/{id:guid}/dispose", Handle)
            .WithName(nameof(DisposeAsset))
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<AssetResponse>> Handle(
        Guid id,
        Request? request,
        AppDbContext db,
        OrgClock clock,
        CurrentUser user,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var asset = await db.RequireAsync<Asset>(id, ct);
        var (previousStatus, formerHolderId) = asset.DisposeAsset();
        await AssetTransitions.RecordStatusChangeAsync(
            db,
            clock,
            user,
            activity,
            asset,
            previousStatus,
            AssetStatus.Disposed,
            formerHolderId,
            ActivityAction.Disposed,
            request?.Note ?? "",
            ct
        );
        await db.SaveChangesAsync(ct);

        var response = await AssetResponse.LoadAsync(db, clock, asset.Id, ct);
        return TypedResults.Ok(response!);
    }
}
