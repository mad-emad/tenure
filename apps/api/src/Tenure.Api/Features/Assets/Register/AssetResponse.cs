using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Register;

public sealed record AssetHolderResponse(
    Guid Id,
    string Name,
    string EmployeeNumber,
    DateOnly? EndDate,
    bool EmploymentEnded
);

public sealed record AssetPhotoResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Url
);

public sealed record AssetHistoryItemResponse(
    Guid Id,
    AssetHistoryKind Kind,
    DateTimeOffset OccurredAt,
    Guid? ActorId,
    string? ActorName,
    Guid? HolderId,
    string? HolderName,
    string? OldValue,
    string? NewValue,
    string Note
);

public sealed record AssetCapabilities(
    bool Assign,
    bool ReturnAsset,
    bool SendToMaintenance,
    bool BackFromMaintenance,
    bool MarkLost,
    bool Dispose,
    bool Delete
)
{
    public static AssetCapabilities For(AssetStatus status) =>
        new(
            Assign: status == AssetStatus.Available,
            ReturnAsset: status == AssetStatus.Assigned,
            SendToMaintenance: status is AssetStatus.Available or AssetStatus.Assigned,
            BackFromMaintenance: status == AssetStatus.UnderMaintenance,
            MarkLost: status is not (AssetStatus.Lost or AssetStatus.Disposed),
            Dispose: status is not (AssetStatus.Lost or AssetStatus.Disposed),
            Delete: status != AssetStatus.Assigned
        );
}

public sealed record AssetResponse(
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
    IReadOnlyList<AssetPhotoResponse> Photos,
    IReadOnlyList<AssetHistoryItemResponse> History,
    AssetCapabilities Can
)
{
    public static string FileUrl(Guid fileId) => $"/api/v1/files/{fileId}";

    internal static async Task<AssetResponse?> LoadAsync(
        AppDbContext db,
        OrgClock clock,
        Guid id,
        CancellationToken ct
    )
    {
        var row = await (
            from asset in db.Set<Asset>().AsNoTracking()
            join type in db.Set<AssetType>().AsNoTracking() on asset.AssetTypeId equals type.Id
            join category in db.Set<AssetCategory>().AsNoTracking()
                on type.AssetCategoryId equals category.Id
            where asset.Id == id
            select new
            {
                Asset = asset,
                Type = type,
                CategoryName = category.Name,
            }
        ).SingleOrDefaultAsync(ct);

        if (row is null)
        {
            return null;
        }

        var holder = await LoadHolderAsync(db, row.Asset.HolderId, clock.Today, ct);
        var photos = await LoadPhotosAsync(db, id, ct);
        var history = await LoadHistoryAsync(db, id, ct);

        return new AssetResponse(
            row.Asset.Id,
            row.Asset.Tag,
            row.Asset.Name,
            row.Asset.Description,
            row.Type.AssetCategoryId,
            row.CategoryName,
            row.Type.Id,
            row.Type.Name,
            row.Type.Icon,
            row.Type.Color,
            row.Asset.PurchasedOn,
            row.Asset.WarrantyExpiresOn,
            row.Asset.Condition,
            row.Asset.Status,
            holder,
            photos,
            history,
            AssetCapabilities.For(row.Asset.Status)
        );
    }

    private static async Task<AssetHolderResponse?> LoadHolderAsync(
        AppDbContext db,
        Guid? holderId,
        DateOnly today,
        CancellationToken ct
    )
    {
        if (holderId is not { } id)
        {
            return null;
        }

        var employee = await db.Set<Employee>()
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new
            {
                e.Id,
                e.Name,
                e.EmployeeNumber,
                e.EndDate,
            })
            .SingleOrDefaultAsync(ct);

        return employee is null
            ? null
            : new AssetHolderResponse(
                employee.Id,
                employee.Name,
                employee.EmployeeNumber,
                employee.EndDate,
                AssetsRules.HasEmploymentEnded(employee.EndDate, today)
            );
    }

    private static Task<List<AssetPhotoResponse>> LoadPhotosAsync(
        AppDbContext db,
        Guid assetId,
        CancellationToken ct
    ) =>
        db.Set<StoredFile>()
            .AsNoTracking()
            .Where(f => f.OwnerKind == FileOwnerKind.AssetImage && f.OwnerId == assetId)
            .OrderBy(f => f.CreatedAt)
            .ThenBy(f => f.Id)
            .Select(f => new AssetPhotoResponse(
                f.Id,
                f.FileName,
                f.ContentType,
                f.SizeBytes,
                FileUrl(f.Id)
            ))
            .ToListAsync(ct);

    private static async Task<List<AssetHistoryItemResponse>> LoadHistoryAsync(
        AppDbContext db,
        Guid assetId,
        CancellationToken ct
    )
    {
        var entries = await db.Set<AssetHistoryEntry>()
            .AsNoTracking()
            .Where(h => h.AssetId == assetId)
            .OrderByDescending(h => h.OccurredAt)
            .ThenByDescending(h => h.Id)
            .ToListAsync(ct);

        var personIds = entries
            .SelectMany(e => new[] { e.ActorId, e.HolderId })
            .Where(p => p.HasValue)
            .Select(p => p!.Value)
            .Distinct()
            .ToList();
        var names =
            personIds.Count == 0
                ? new Dictionary<Guid, string>()
                : await db.Set<Employee>()
                    .AsNoTracking()
                    .Where(e => personIds.Contains(e.Id))
                    .ToDictionaryAsync(e => e.Id, e => e.Name, ct);

        return entries
            .Select(e => new AssetHistoryItemResponse(
                e.Id,
                e.Kind,
                e.OccurredAt,
                e.ActorId,
                e.ActorId is { } aid ? names.GetValueOrDefault(aid) : null,
                e.HolderId,
                e.HolderId is { } hid ? names.GetValueOrDefault(hid) : null,
                e.OldValue,
                e.NewValue,
                e.Note
            ))
            .ToList();
    }
}
