using System.Text.Json;
using System.Text.Json.Serialization;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

internal static class AssetBuilders
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    // Minimal PNG header sufficient for leading-byte content detection (SEC-54).
    public static readonly byte[] SamplePng =
    [
        0x89,
        0x50,
        0x4E,
        0x47,
        0x0D,
        0x0A,
        0x1A,
        0x0A,
        0x00,
        0x00,
        0x00,
        0x0D,
        0x49,
        0x48,
        0x44,
        0x52,
        0x01,
        0x02,
    ];

    public static async Task<AssetCategory> AddAssetCategoryAsync(
        this TestOrganization org,
        string name = "IT equipment",
        string description = "",
        CancellationToken ct = default
    )
    {
        var category = new AssetCategory(name, description);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(category);
                return Task.CompletedTask;
            },
            ct
        );
        return category;
    }

    public static async Task<AssetType> AddAssetTypeAsync(
        this TestOrganization org,
        AssetCategory category,
        string name = "Laptop",
        string icon = "laptop",
        TagColor color = TagColor.Blue,
        CancellationToken ct = default
    )
    {
        var type = new AssetType(category.Id, name, "");
        type.Change(category, name, "", icon, color);
        await org.WriteAsync(
            (_, db) =>
            {
                db.Add(type);
                return Task.CompletedTask;
            },
            ct
        );
        return type;
    }

    public static async Task<Asset> AddAssetAsync(
        this TestOrganization org,
        AssetType type,
        string tag,
        string name = "Work Laptop",
        AssetCondition condition = AssetCondition.New,
        TestPerson? holder = null,
        DateOnly? purchasedOn = null,
        CancellationToken ct = default
    )
    {
        var date = purchasedOn ?? org.Today.AddDays(-10);
        var asset = new Asset(type.Id, tag.Trim().ToUpperInvariant(), name, date);
        asset.ChangeDetails(type, asset.Tag, name, "", date, date.AddYears(2), condition);
        await org.WriteAsync(
            async (_, db) =>
            {
                db.Add(asset);
                var now = org.Api.Clock.GetUtcNow();
                db.Add(
                    new AssetHistoryEntry(
                        asset.Id,
                        AssetHistoryKind.Created,
                        now.AddMinutes(-5),
                        org.Admin.Id,
                        null,
                        null,
                        null,
                        ""
                    )
                );
                if (holder is not null)
                {
                    var employee = await db.Set<Employee>().FindAsync([holder.Id], ct);
                    asset.Assign(employee!);
                    db.Add(
                        new AssetHistoryEntry(
                            asset.Id,
                            AssetHistoryKind.Assigned,
                            now.AddMinutes(-1),
                            org.Admin.Id,
                            holder.Id,
                            null,
                            null,
                            ""
                        )
                    );
                }
            },
            ct
        );
        return asset;
    }

    public static async Task EndEmploymentAsync(
        this TestOrganization org,
        Guid employeeId,
        DateOnly endDate,
        CancellationToken ct
    )
    {
        await org.WriteAsync(
            async (_, db) =>
            {
                var employee = await db.Set<Employee>().FindAsync([employeeId], ct);
                employee!.EndEmployment(endDate, EmploymentEndReason.Resigned);
            },
            ct
        );
    }
}
