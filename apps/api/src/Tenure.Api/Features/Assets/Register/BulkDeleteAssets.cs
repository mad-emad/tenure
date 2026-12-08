using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>POST /api/v1/assets/bulk-delete</c>: deletes several assets all-or-nothing; refuses and
/// names every held asset when any selected asset is Assigned (02-rules/assets.md AST-13).
/// </summary>
public static class BulkDeleteAssets
{
    public sealed record Request
    {
        [Required, MinLength(1), MaxLength(AssetsRules.MaxBulkDelete)]
        public required IReadOnlyList<Guid> AssetIds { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/bulk-delete", Handle)
            .WithName(nameof(BulkDeleteAssets))
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<NoContent> Handle(
        Request request,
        AppDbContext db,
        FileUploads uploads,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        var assets = await db.RequireReferencesAsync<Asset>(request.AssetIds, "assetIds", ct);
        var held = assets
            .Where(a => a.Status == AssetStatus.Assigned)
            .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Tag, StringComparer.Ordinal)
            .ToList();
        if (held.Count > 0)
        {
            var names = string.Join(", ", held.Select(a => $"{a.Name} ({a.Tag})"));
            throw new DomainException(
                CommonErrors.InUse,
                $"Return assigned assets before deleting: {names}."
            );
        }

        await uploads.DeleteForOwnersAsync(
            FileOwnerKind.AssetImage,
            [.. assets.Select(a => a.Id)],
            ct
        );
        db.RemoveRange(assets);
        foreach (var asset in assets)
        {
            activity.Record(ActivityAction.Deleted, asset);
        }

        await uploads.SaveAsync(ct);
        return TypedResults.NoContent();
    }
}
