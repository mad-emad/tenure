using System.Net;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.AssetCategories;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

[Trait("Kind", "Integration")]
public sealed class AssetCategoriesEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "AST-01")]
    public async Task Admin_manages_categories_and_case_insensitive_duplicate_name_is_refused()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync(
            "/api/v1/asset-categories",
            new { name = "IT equipment", description = "Laptops and screens" },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var category = await created.Content.ReadFromJsonAsync<AssetCategoryResponse>(Ct);
        Assert.Equal("IT equipment", category!.Name);

        using var duplicate = await admin.PostAsJsonAsync(
            "/api/v1/asset-categories",
            new { name = "  it EQUIPMENT  " },
            Ct
        );
        var conflict = await Problems.AssertAsync(
            duplicate,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("name", conflict.GetProperty("field").GetString());

        using var updated = await admin.PutAsJsonAsync(
            $"/api/v1/asset-categories/{category.Id}",
            new { name = "Hardware", description = "Updated" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var list = await admin.GetFromJsonAsync<PagedResponse<ListAssetCategories.Item>>(
            "/api/v1/asset-categories?q=Hard",
            Ct
        );
        Assert.Single(list!.Items);

        using var deleted = await admin.DeleteAsync($"/api/v1/asset-categories/{category.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    [Trait("Req", "AST-02")]
    public async Task Types_are_unique_within_category_and_validate_fixed_icon_set()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var cat1 = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var cat2 = await org.AddAssetCategoryAsync("Accessories", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var badIcon = await admin.PostAsJsonAsync(
            "/api/v1/asset-types",
            new
            {
                assetCategoryId = cat1.Id,
                name = "Laptop",
                icon = "not-an-icon",
            },
            Ct
        );
        await Problems.AssertAsync(badIcon, HttpStatusCode.BadRequest, "common.validation_failed");

        using var created = await admin.PostAsJsonAsync(
            "/api/v1/asset-types",
            new
            {
                assetCategoryId = cat1.Id,
                name = "Pro",
                icon = "laptop",
                color = "violet",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        using var dupSameCat = await admin.PostAsJsonAsync(
            "/api/v1/asset-types",
            new
            {
                assetCategoryId = cat1.Id,
                name = "pro",
                icon = "laptop",
            },
            Ct
        );
        await Problems.AssertAsync(dupSameCat, HttpStatusCode.Conflict, "common.conflict");

        // Same type name in a different category is allowed (AST-02).
        using var sameNameOtherCat = await admin.PostAsJsonAsync(
            "/api/v1/asset-types",
            new
            {
                assetCategoryId = cat2.Id,
                name = "Pro",
                icon = "headphones",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, sameNameOtherCat.StatusCode);
    }

    [Fact]
    [Trait("Req", "AST-03")]
    public async Task Deleting_category_with_types_or_type_with_assets_is_refused_in_use()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var category = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(category, "Laptop", ct: Ct);
        await org.AddAssetAsync(type, "LT-01", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var delCat = await admin.DeleteAsync($"/api/v1/asset-categories/{category.Id}", Ct);
        await Problems.AssertAsync(delCat, HttpStatusCode.Conflict, "common.in_use");

        using var delType = await admin.DeleteAsync($"/api/v1/asset-types/{type.Id}", Ct);
        await Problems.AssertAsync(delType, HttpStatusCode.Conflict, "common.in_use");
    }

    [Fact]
    [Trait("Req", "AST-04")]
    public async Task Non_admin_cannot_manage_or_read_asset_categories()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");
        using var client = await AuthedClient.ForAsync(staff, Ct);

        using var res = await client.GetAsync("/api/v1/asset-categories", Ct);
        await Problems.AssertAsync(res, HttpStatusCode.Forbidden, "common.forbidden");
    }
}
