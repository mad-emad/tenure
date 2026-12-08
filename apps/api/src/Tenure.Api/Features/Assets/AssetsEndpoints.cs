using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Assets.AssetCategories;
using Tenure.Api.Features.Assets.AssetTypes;
using Tenure.Api.Features.Assets.Register;

namespace Tenure.Api.Features.Assets;

/// <summary>
/// The Assets module's services and route groups (05-architecture.md API-05, API-56).
/// </summary>
public sealed class AssetsEndpoints : IEndpointGroup
{
    private const string Tag = "assets";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<IDemoSeed, AssetsDemoSeed>();
        services.AddScoped<IFileReadRule, AssetImageFileReadRule>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var categories = app.MapApiGroup("asset-categories", Tag);
        ListAssetCategories.Map(categories);
        ListAssetCategoryOptions.Map(categories);
        GetAssetCategory.Map(categories);
        CreateAssetCategory.Map(categories);
        UpdateAssetCategory.Map(categories);
        DeleteAssetCategory.Map(categories);

        var types = app.MapApiGroup("asset-types", Tag);
        ListAssetTypes.Map(types);
        ListAssetTypeOptions.Map(types);
        GetAssetType.Map(types);
        CreateAssetType.Map(types);
        UpdateAssetType.Map(types);
        DeleteAssetType.Map(types);

        var assets = app.MapApiGroup("assets", Tag);
        ListAssets.Map(assets);
        GetAssetSummary.Map(assets);
        ListEmployeeAssetHistory.Map(assets);
        GetAsset.Map(assets);
        CreateAsset.Map(assets);
        UpdateAsset.Map(assets);
        DeleteAsset.Map(assets);
        BulkDeleteAssets.Map(assets);
        AddAssetPhoto.Map(assets);
        DeleteAssetPhoto.Map(assets);
        AssignAsset.Map(assets);
        ReturnAsset.Map(assets);
        SendAssetToMaintenance.Map(assets);
        ReturnAssetFromMaintenance.Map(assets);
        MarkAssetLost.Map(assets);
        DisposeAsset.Map(assets);

        var mine = app.MapApiGroup("me/assets", Tag);
        ListMyAssets.Map(mine);
    }
}
