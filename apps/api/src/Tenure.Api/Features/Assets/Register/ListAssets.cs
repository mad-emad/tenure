using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Register;

/// <summary>
/// <c>GET /api/v1/assets</c>: Organization asset list, paged, searchable by name and tag,
/// filterable by status, category, type, condition, holder and ended-holder recovery filter,
/// sortable by name, tag, purchase date and status (02-rules/assets.md AST-41).
/// </summary>
public static class ListAssets
{
    /// <summary>
    /// One row of the register. It carries every field the edit dialog shows, the description
    /// included, so editing from the list never blanks one (AST-12).
    /// </summary>
    public sealed record Item(
        Guid Id,
        string Tag,
        string Name,
        string Description,
        Guid AssetCategoryId,
        string CategoryName,
        Guid AssetTypeId,
        string TypeName,
        string TypeIcon,
        TagColor TypeColor,
        DateOnly PurchasedOn,
        DateOnly? WarrantyExpiresOn,
        AssetCondition Condition,
        AssetStatus Status,
        AssetHolderResponse? Holder,
        DateTimeOffset? AssignedAt,
        int PhotoCount,
        AssetCapabilities Can
    );

    public sealed record Filter(
        AssetStatus? Status,
        Guid? AssetCategoryId,
        Guid? AssetTypeId,
        AssetCondition? Condition,
        Guid? HolderId,
        bool? HolderEnded
    );

    private sealed class Row
    {
        public Guid Id { get; init; }
        public string Tag { get; init; } = "";
        public string Name { get; init; } = "";
        public string Description { get; init; } = "";
        public Guid AssetCategoryId { get; init; }
        public string CategoryName { get; init; } = "";
        public Guid AssetTypeId { get; init; }
        public string TypeName { get; init; } = "";
        public string TypeIcon { get; init; } = "";
        public TagColor TypeColor { get; init; }
        public DateOnly PurchasedOn { get; init; }
        public DateOnly? WarrantyExpiresOn { get; init; }
        public AssetCondition Condition { get; init; }
        public AssetStatus Status { get; init; }
        public Guid? HolderId { get; init; }
        public string? HolderName { get; init; }
        public string? HolderNumber { get; init; }
        public DateOnly? HolderEndDate { get; init; }
    }

    private static readonly SortKeys<Row> Sorts = new("name")
    {
        ["name"] = r => r.Name,
        ["tag"] = r => r.Tag,
        ["purchasedOn"] = r => r.PurchasedOn,
        ["status"] = r => r.Status,
    };

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("", Handle)
            .WithName(nameof(ListAssets))
            .WithDescription("`q` searches the asset name and asset tag.")
            .RequireAuthorization(Policies.Admin);

    internal static async Task<Ok<PagedResponse<Item>>> Handle(
        [AsParameters] PagedRequest paging,
        [AsParameters] Filter filter,
        AppDbContext db,
        OrgClock clock,
        CancellationToken ct
    )
    {
        var today = clock.Today;
        var page = await BuildQuery(db, filter, today)
            .WhereSearch(paging.Q, r => r.Name, r => r.Tag)
            .SortBy(paging.Sort, Sorts)
            .ToPagedResponseAsync(paging, ct);

        var items = await ProjectAsync(db, page.Items, today, ct);
        return TypedResults.Ok(
            new PagedResponse<Item>(items, page.Total, page.Page, page.PageSize)
        );
    }

    private static IQueryable<Row> BuildQuery(AppDbContext db, Filter filter, DateOnly today)
    {
        var query =
            from asset in db.Set<Asset>().AsNoTracking()
            join type in db.Set<AssetType>().AsNoTracking() on asset.AssetTypeId equals type.Id
            join category in db.Set<AssetCategory>().AsNoTracking()
                on type.AssetCategoryId equals category.Id
            join employee in db.Set<Employee>().AsNoTracking()
                on asset.HolderId equals employee.Id
                into holders
            from holder in holders.DefaultIfEmpty()
            select new Row
            {
                Id = asset.Id,
                Tag = asset.Tag,
                Name = asset.Name,
                Description = asset.Description,
                AssetCategoryId = type.AssetCategoryId,
                CategoryName = category.Name,
                AssetTypeId = type.Id,
                TypeName = type.Name,
                TypeIcon = type.Icon,
                TypeColor = type.Color,
                PurchasedOn = asset.PurchasedOn,
                WarrantyExpiresOn = asset.WarrantyExpiresOn,
                Condition = asset.Condition,
                Status = asset.Status,
                HolderId = asset.HolderId,
                HolderName = holder == null ? null : holder.Name,
                HolderNumber = holder == null ? null : holder.EmployeeNumber,
                HolderEndDate = holder == null ? null : holder.EndDate,
            };

        return ApplyFilters(query, filter, today);
    }

    private static IQueryable<Row> ApplyFilters(
        IQueryable<Row> query,
        Filter filter,
        DateOnly today
    )
    {
        if (filter.Status is { } s)
        {
            query = query.Where(r => r.Status == s);
        }

        if (filter.AssetCategoryId is { } catId)
        {
            query = query.Where(r => r.AssetCategoryId == catId);
        }

        if (filter.AssetTypeId is { } typeId)
        {
            query = query.Where(r => r.AssetTypeId == typeId);
        }

        if (filter.Condition is { } cond)
        {
            query = query.Where(r => r.Condition == cond);
        }

        if (filter.HolderId is { } hId)
        {
            query = query.Where(r => r.HolderId == hId);
        }

        if (filter.HolderEnded == true)
        {
            // AST-41, EXIT-27: assets still held by someone whose employment has ended.
            query = query.Where(r =>
                r.Status == AssetStatus.Assigned
                && r.HolderId != null
                && r.HolderEndDate != null
                && r.HolderEndDate < today
            );
        }

        return query;
    }

    private static async Task<List<Item>> ProjectAsync(
        AppDbContext db,
        IReadOnlyList<Row> rows,
        DateOnly today,
        CancellationToken ct
    )
    {
        var assetIds = rows.Select(r => r.Id).ToList();
        var photoCounts =
            assetIds.Count == 0
                ? new Dictionary<Guid, int>()
                : await db.Set<StoredFile>()
                    .AsNoTracking()
                    .Where(f =>
                        f.OwnerKind == FileOwnerKind.AssetImage && assetIds.Contains(f.OwnerId)
                    )
                    .GroupBy(f => f.OwnerId)
                    .Select(g => new { g.Key, Count = g.Count() })
                    .ToDictionaryAsync(g => g.Key, g => g.Count, ct);

        var assignedIds = rows.Where(r => r.Status == AssetStatus.Assigned)
            .Select(r => r.Id)
            .ToList();
        var assignedDates =
            assignedIds.Count == 0
                ? new Dictionary<Guid, DateTimeOffset>()
                : await db.Set<AssetHistoryEntry>()
                    .AsNoTracking()
                    .Where(h =>
                        assignedIds.Contains(h.AssetId) && h.Kind == AssetHistoryKind.Assigned
                    )
                    .GroupBy(h => h.AssetId)
                    .Select(g => new { g.Key, At = g.Max(h => h.OccurredAt) })
                    .ToDictionaryAsync(g => g.Key, g => g.At, ct);

        return rows.Select(r => ToItem(r, today, photoCounts, assignedDates)).ToList();
    }

    private static Item ToItem(
        Row r,
        DateOnly today,
        Dictionary<Guid, int> photoCounts,
        Dictionary<Guid, DateTimeOffset> assignedDates
    ) =>
        new(
            r.Id,
            r.Tag,
            r.Name,
            r.Description,
            r.AssetCategoryId,
            r.CategoryName,
            r.AssetTypeId,
            r.TypeName,
            r.TypeIcon,
            r.TypeColor,
            r.PurchasedOn,
            r.WarrantyExpiresOn,
            r.Condition,
            r.Status,
            r.HolderId is { } holderId
                ? new AssetHolderResponse(
                    holderId,
                    r.HolderName ?? "",
                    r.HolderNumber ?? "",
                    r.HolderEndDate,
                    AssetsRules.HasEmploymentEnded(r.HolderEndDate, today)
                )
                : null,
            r.Status == AssetStatus.Assigned && assignedDates.TryGetValue(r.Id, out var at)
                ? at
                : null,
            photoCounts.GetValueOrDefault(r.Id),
            AssetCapabilities.For(r.Status)
        );
}
