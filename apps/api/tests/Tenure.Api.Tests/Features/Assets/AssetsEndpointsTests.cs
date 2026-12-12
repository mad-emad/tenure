using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Assets.Register;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

[Trait("Kind", "Integration")]
public sealed class AssetsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "AST-10")]
    public async Task Create_asset_validates_type_category_and_future_purchase_date()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var cat1 = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var cat2 = await org.AddAssetCategoryAsync("Displays", ct: Ct);
        var laptop = await org.AddAssetTypeAsync(cat1, "Laptop", ct: Ct);
        var monitor = await org.AddAssetTypeAsync(cat2, "Monitor", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var wrongCat = await admin.PostAsJsonAsync(
            "/api/v1/assets",
            AssetPayload(cat1.Id, monitor.Id, "LT-01", "Laptop", org.Today),
            Ct
        );
        await Problems.AssertAsync(wrongCat, HttpStatusCode.BadRequest, "common.validation_failed");

        using var futurePurchase = await admin.PostAsJsonAsync(
            "/api/v1/assets",
            AssetPayload(cat1.Id, laptop.Id, "LT-01", "Laptop", org.Today.AddDays(1)),
            Ct
        );
        await Problems.AssertAsync(
            futurePurchase,
            HttpStatusCode.BadRequest,
            "common.validation_failed"
        );
    }

    [Fact]
    [Trait("Req", "AST-10")]
    public async Task Create_asset_normalizes_tag_writes_history_and_refuses_duplicates()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var laptop = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var created = await admin.PostAsJsonAsync(
            "/api/v1/assets",
            AssetPayload(
                cat.Id,
                laptop.Id,
                " lt-0042 ",
                "ThinkPad",
                org.Today,
                org.Today.AddYears(2)
            ),
            Ct
        );
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var asset = await created.Content.ReadFromJsonAsync<AssetResponse>(AssetBuilders.Json, Ct);
        Assert.Equal("LT-0042", asset!.Tag);
        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.Holder);
        Assert.Single(asset.History, h => h.Kind == AssetHistoryKind.Created);

        using var duplicate = await admin.PostAsJsonAsync(
            "/api/v1/assets",
            AssetPayload(cat.Id, laptop.Id, "LT-0042", "Another", org.Today),
            Ct
        );
        var conflict = await Problems.AssertAsync(
            duplicate,
            HttpStatusCode.Conflict,
            "common.conflict"
        );
        Assert.Equal("tag", conflict.GetProperty("field").GetString());
    }

    [Fact]
    [Trait("Req", "AST-12")]
    public async Task Editing_asset_changes_descriptive_fields_logs_condition_and_works_on_lost()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        var asset = await org.AddAssetAsync(type, "LT-10", "Old Name", AssetCondition.New, ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var lost = await admin.PostAsJsonAsync(
            $"/api/v1/assets/{asset.Id}/mark-lost",
            new { note = "Lost on train" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, lost.StatusCode);

        using var edited = await admin.PutAsJsonAsync(
            $"/api/v1/assets/{asset.Id}",
            new
            {
                assetCategoryId = cat.Id,
                assetTypeId = type.Id,
                tag = "LT-10",
                name = "Renamed Laptop",
                description = "Updated description",
                purchasedOn = asset.PurchasedOn.ToString("O", CultureInfo.InvariantCulture),
                condition = "poor",
            },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var detail = await edited.Content.ReadFromJsonAsync<AssetResponse>(AssetBuilders.Json, Ct);
        Assert.Equal("Renamed Laptop", detail!.Name);
        Assert.Equal(AssetStatus.Lost, detail.Status);
        Assert.Contains(detail.History, h =>
            h.Kind == AssetHistoryKind.ConditionChanged
            && string.Equals(h.OldValue, "New", StringComparison.Ordinal)
            && string.Equals(h.NewValue, "Poor", StringComparison.Ordinal)
        );
        // The register's row carries the description, so an edit from the list keeps it.
        var list = await admin.GetFromJsonAsync<PagedResponse<ListAssets.Item>>(
            "/api/v1/assets?q=LT-10",
            AssetBuilders.Json,
            Ct
        );
        Assert.Equal("Updated description", Assert.Single(list!.Items).Description);
    }

    [Fact]
    [Trait("Req", "AST-13")]
    public async Task Delete_and_bulk_delete_refuse_assigned_assets_all_or_nothing()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Sam Staff");
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        var free1 = await org.AddAssetAsync(type, "LT-FREE-1", "Free One", ct: Ct);
        var free2 = await org.AddAssetAsync(type, "LT-FREE-2", "Free Two", ct: Ct);
        var held = await org.AddAssetAsync(type, "LT-HELD", "Held Laptop", holder: staff, ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var delHeld = await admin.DeleteAsync($"/api/v1/assets/{held.Id}", Ct);
        await Problems.AssertAsync(delHeld, HttpStatusCode.Conflict, "common.in_use");

        using var bulkRefused = await admin.PostAsJsonAsync(
            "/api/v1/assets/bulk-delete",
            new { assetIds = new[] { free1.Id, held.Id } },
            Ct
        );
        var problem = await Problems.AssertAsync(
            bulkRefused,
            HttpStatusCode.Conflict,
            "common.in_use"
        );
        Assert.Contains(
            "Held Laptop",
            problem.GetProperty("detail").GetString(),
            StringComparison.Ordinal
        );
        Assert.True(await org.ReadAsync(db => db.Set<Asset>().AnyAsync(a => a.Id == free1.Id, Ct)));

        using var bulkOk = await admin.PostAsJsonAsync(
            "/api/v1/assets/bulk-delete",
            new { assetIds = new[] { free1.Id, free2.Id } },
            Ct
        );
        Assert.Equal(HttpStatusCode.NoContent, bulkOk.StatusCode);
        Assert.False(
            await org.ReadAsync(db => db.Set<Asset>().AnyAsync(a => a.Id == free1.Id, Ct))
        );
    }

    [Fact]
    [Trait("Req", "SEC-52")]
    public async Task Asset_photo_upload_enforces_limit_and_read_rule_allows_admin_and_current_holder_only()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var holder = await org.AddPersonAsync(Ct, "Hana Holder");
        var peer = await org.AddPersonAsync(Ct, "Pete Peer");
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        var asset = await org.AddAssetAsync(
            type,
            "LT-PHOTO",
            "Photo Laptop",
            holder: holder,
            ct: Ct
        );
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var holderClient = await AuthedClient.ForAsync(holder, Ct);
        using var peerClient = await AuthedClient.ForAsync(peer, Ct);

        var photoId = Guid.Empty;
        for (var i = 0; i < 5; i++)
        {
            using var res = await UploadPhotoAsync(admin, asset.Id, $"photo-{i}.png");
            Assert.Equal(HttpStatusCode.Created, res.StatusCode);
            photoId = (await res.Content.ReadFromJsonAsync<AssetPhotoResponse>(Ct))!.Id;
        }

        using (var sixth = await UploadPhotoAsync(admin, asset.Id, "sixth.png"))
        {
            await Problems.AssertAsync(
                sixth,
                HttpStatusCode.BadRequest,
                "common.validation_failed"
            );
        }

        await AssertPhotoAccessAndReturnAsync(admin, holderClient, peerClient, asset.Id, photoId);

        var deleted = await admin.DeleteAsync($"/api/v1/assets/{asset.Id}/photos/{photoId}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(
            4,
            await org.ReadAsync(db =>
                db.Set<StoredFile>().CountAsync(f => f.OwnerId == asset.Id, Ct)
            )
        );
    }

    private static async Task AssertPhotoAccessAndReturnAsync(
        HttpClient admin,
        HttpClient holder,
        HttpClient peer,
        Guid assetId,
        Guid photoId
    )
    {
        Assert.Equal(
            HttpStatusCode.OK,
            (await admin.GetAsync($"/api/v1/files/{photoId}", Ct)).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.OK,
            (await holder.GetAsync($"/api/v1/files/{photoId}", Ct)).StatusCode
        );
        await Problems.AssertAsync(
            await peer.GetAsync($"/api/v1/files/{photoId}", Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );
        var returned = await admin.PostAsJsonAsync($"/api/v1/assets/{assetId}/return", new { }, Ct);
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        await Problems.AssertAsync(
            await holder.GetAsync($"/api/v1/files/{photoId}", Ct),
            HttpStatusCode.Forbidden,
            "common.forbidden"
        );
    }

    private static object AssetPayload(
        Guid categoryId,
        Guid typeId,
        string tag,
        string name,
        DateOnly purchasedOn,
        DateOnly? warrantyExpiresOn = null
    ) =>
        new
        {
            assetCategoryId = categoryId,
            assetTypeId = typeId,
            tag,
            name,
            purchasedOn = purchasedOn.ToString("O", CultureInfo.InvariantCulture),
            warrantyExpiresOn = warrantyExpiresOn?.ToString("O", CultureInfo.InvariantCulture),
            condition = "new",
        };

    private static async Task<HttpResponseMessage> UploadPhotoAsync(
        HttpClient client,
        Guid assetId,
        string fileName
    )
    {
        using var form = new MultipartFormDataContent();
        var content = new ByteArrayContent(AssetBuilders.SamplePng);
        content.Headers.ContentType = new("image/png");
        form.Add(content, "file", fileName);
        return await client.PostAsync($"/api/v1/assets/{assetId}/photos", form, Ct);
    }
}
