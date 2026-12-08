using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>GET /api/v1/assets/employees/{id}/history</c>: assets an employee held before, paired from
/// Assigned and Returned history entries with dates (02-rules/assets.md AST-31). Admin-only.
/// </summary>
public static class ListEmployeeAssetHistory
{
    public sealed record Item(
        Guid Id,
        Guid AssetId,
        string AssetTag,
        string AssetName,
        string TypeName,
        DateTimeOffset? AssignedAt,
        DateTimeOffset ReturnedAt,
        string Note
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public Guid AssetId { get; init; }
        public string AssetTag { get; init; } = "";
        public string AssetName { get; init; } = "";
        public string TypeName { get; init; } = "";
        public DateTimeOffset? AssignedAt { get; init; }
        public DateTimeOffset ReturnedAt { get; init; }
        public string Note { get; init; } = "";
    }

    private static readonly SortKeys<Row> Sorts = new("-returnedAt")
    {
        ["returnedAt"] = r => r.ReturnedAt,
        ["assetName"] = r => r.AssetName,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("/employees/{id:guid}/history", Handle)
            .WithName(nameof(ListEmployeeAssetHistory))
            .WithDescription("`q` searches the asset name and asset tag.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        Guid id,
        [AsParameters] PagedRequest paging,
        AppDbContext db,
        CancellationToken ct
    )
    {
        await db.RequireAsync<Employee>(id, ct);

        var query =
            from returned in db.Set<AssetHistoryEntry>().AsNoTracking()
            join asset in db.Set<Asset>().AsNoTracking() on returned.AssetId equals asset.Id
            join type in db.Set<AssetType>().AsNoTracking() on asset.AssetTypeId equals type.Id
            where returned.HolderId == id && returned.Kind == AssetHistoryKind.Returned
            select new Row
            {
                Id = returned.Id,
                AssetId = asset.Id,
                AssetTag = asset.Tag,
                AssetName = asset.Name,
                TypeName = type.Name,
                AssignedAt = db.Set<AssetHistoryEntry>()
                    .Where(a =>
                        a.AssetId == returned.AssetId
                        && a.HolderId == id
                        && a.Kind == AssetHistoryKind.Assigned
                        && a.OccurredAt <= returned.OccurredAt
                    )
                    .Max(a => (DateTimeOffset?)a.OccurredAt),
                ReturnedAt = returned.OccurredAt,
                Note = returned.Note,
            };

        var page = await query
            .WhereSearch(paging.Q, r => r.AssetName, r => r.AssetTag)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        return TypedResults.Ok(
            new PagedResponse<Item>(
                [
                    .. page.Items.Select(r => new Item(
                        r.Id,
                        r.AssetId,
                        r.AssetTag,
                        r.AssetName,
                        r.TypeName,
                        r.AssignedAt,
                        r.ReturnedAt,
                        r.Note
                    )),
                ],
                page.Total,
                page.Page,
                page.PageSize
            )
        );
    }
}
