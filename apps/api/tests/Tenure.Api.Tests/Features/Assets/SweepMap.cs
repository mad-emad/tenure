using Tenure.Api.Common.Files;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

/// <summary>The Assets module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class AssetsSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/asset-categories"] = typeof(AssetCategory),
            ["/api/v1/asset-types"] = typeof(AssetType),
            ["/api/v1/assets"] = typeof(Asset),
            ["/api/v1/assets/employees"] = typeof(Employee),
            ["/api/v1/assets/{id}/photos"] = typeof(StoredFile),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["assetCategoryId"] = typeof(AssetCategory),
            ["assetTypeId"] = typeof(AssetType),
            ["holderId"] = typeof(Employee),
            ["assetIds"] = typeof(Asset),
        };
}
