using System.Net;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Assets;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.Assets.Register;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

[Trait("Kind", "Integration")]
public sealed class AssetActionsEndpointsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "AST-21")]
    public async Task Assign_refuses_ended_or_assigned_allows_invited_and_return_records_history()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var invited = await org.AddPersonAsync(Ct, "Ivy Invited", activated: false);
        var ended = await org.AddPersonAsync(Ct, "Ed Ended", joiningDate: org.Today.AddDays(-30));
        await org.EndEmploymentAsync(ended.Id, org.Today.AddDays(-1), Ct);
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        var asset = await org.AddAssetAsync(type, "LT-LIFE", "Lifecycle Laptop", ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        using var endedRes = await admin.PostAsJsonAsync(
            $"/api/v1/assets/{asset.Id}/assign",
            new { holderId = ended.Id },
            Ct
        );
        await Problems.AssertAsync(endedRes, HttpStatusCode.BadRequest, "common.validation_failed");

        using var toInvited = await admin.PostAsJsonAsync(
            $"/api/v1/assets/{asset.Id}/assign",
            new { holderId = invited.Id, note = "Pre-onboarding" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, toInvited.StatusCode);

        using var doubleAssign = await admin.PostAsJsonAsync(
            $"/api/v1/assets/{asset.Id}/assign",
            new { holderId = org.Admin.Id },
            Ct
        );
        await Problems.AssertAsync(doubleAssign, HttpStatusCode.Conflict, "common.state_changed");

        using var returned = await admin.PostAsJsonAsync(
            $"/api/v1/assets/{asset.Id}/return",
            new { condition = "good", note = "Reassigned" },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        var afterReturn = await returned.Content.ReadFromJsonAsync<AssetResponse>(
            AssetBuilders.Json,
            Ct
        );
        Assert.Equal(AssetStatus.Available, afterReturn!.Status);
        Assert.Equal(AssetCondition.Good, afterReturn.Condition);
        Assert.Contains(afterReturn.History, h =>
            h.Kind == AssetHistoryKind.Returned && h.HolderId == invited.Id
        );

        var history = await admin.GetFromJsonAsync<PagedResponse<ListEmployeeAssetHistory.Item>>(
            $"/api/v1/assets/employees/{invited.Id}/history",
            Ct
        );
        var entry = Assert.Single(history!.Items);
        Assert.Equal(asset.Id, entry.AssetId);
        Assert.NotNull(entry.AssignedAt);
    }

    [Fact]
    [Trait("Req", "AST-30")]
    public async Task Assigning_asset_notifies_holder_and_exposes_only_their_held_assets_under_me()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var active = await org.AddPersonAsync(Ct, "Ana Active");
        var peer = await org.AddPersonAsync(Ct, "Pete Peer");
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        var asset = await org.AddAssetAsync(type, "LT-SELF", "Ana Laptop", ct: Ct);
        await org.AddAssetAsync(type, "LT-PEER", "Peer Laptop", holder: peer, ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var activeClient = await AuthedClient.ForAsync(active, Ct);

        using var toActive = await admin.PostAsJsonAsync(
            $"/api/v1/assets/{asset.Id}/assign",
            new { holderId = active.Id },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, toActive.StatusCode);
        Assert.True(
            await org.ReadAsync(db =>
                db.Set<Notification>()
                    .AnyAsync(
                        n => n.RecipientId == active.Id && n.Type == NotificationKind.AssetAssigned,
                        Ct
                    )
            )
        );

        // Warm admin list first (TEST-29), then check self Me list.
        var all = await admin.GetFromJsonAsync<PagedResponse<ListAssets.Item>>(
            "/api/v1/assets",
            AssetBuilders.Json,
            Ct
        );
        Assert.Equal(2, all!.Items.Count);
        var mine = await activeClient.GetFromJsonAsync<PagedResponse<ListMyAssets.Item>>(
            "/api/v1/me/assets",
            AssetBuilders.Json,
            Ct
        );
        Assert.Single(mine!.Items, i => string.Equals(i.Tag, "LT-SELF", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Req", "AST-23")]
    public async Task Maintenance_lost_and_dispose_auto_return_held_assets_and_respect_final_states()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var staff = await org.AddPersonAsync(Ct, "Lina Staff");
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        var a1 = await org.AddAssetAsync(type, "LT-MNT", "Maint Laptop", holder: staff, ct: Ct);
        var a2 = await org.AddAssetAsync(type, "LT-LOST", "Lost Laptop", holder: staff, ct: Ct);
        var a3 = await org.AddAssetAsync(type, "LT-DISP", "Disp Laptop", holder: staff, ct: Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        var mnt = await PostActionAsync(admin, a1.Id, "send-to-maintenance", "Battery swap");
        Assert.Equal(AssetStatus.UnderMaintenance, mnt.Status);
        Assert.Null(mnt.Holder);
        Assert.Contains(mnt.History, h =>
            h.Kind == AssetHistoryKind.Returned && h.HolderId == staff.Id
        );
        Assert.Contains(mnt.History, h =>
            h.Kind == AssetHistoryKind.StatusChanged
            && string.Equals(h.NewValue, "UnderMaintenance", StringComparison.Ordinal)
        );

        var back = await PostActionAsync(admin, a1.Id, "back-from-maintenance", "Fixed");
        Assert.Equal(AssetStatus.Available, back.Status);

        var lost = await PostActionAsync(admin, a2.Id, "mark-lost", "Left in cab");
        Assert.Equal(AssetStatus.Lost, lost.Status);
        Assert.Contains(lost.History, h =>
            h.Kind == AssetHistoryKind.Returned && h.HolderId == staff.Id
        );
        await Problems.AssertAsync(
            await admin.PostAsJsonAsync($"/api/v1/assets/{a2.Id}/dispose", new { }, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );

        var disp = await PostActionAsync(admin, a3.Id, "dispose", "End of life");
        Assert.Equal(AssetStatus.Disposed, disp.Status);
        Assert.Contains(disp.History, h =>
            h.Kind == AssetHistoryKind.Returned && h.HolderId == staff.Id
        );
        await Problems.AssertAsync(
            await admin.PostAsJsonAsync($"/api/v1/assets/{a3.Id}/mark-lost", new { }, Ct),
            HttpStatusCode.Conflict,
            "common.state_changed"
        );
    }

    private static async Task<AssetResponse> PostActionAsync(
        HttpClient client,
        Guid assetId,
        string action,
        string note
    )
    {
        using var res = await client.PostAsJsonAsync(
            $"/api/v1/assets/{assetId}/{action}",
            new { note },
            Ct
        );
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        return (await res.Content.ReadFromJsonAsync<AssetResponse>(AssetBuilders.Json, Ct))!;
    }

    [Fact]
    [Trait("Req", "AST-41")]
    public async Task Filters_recovery_flag_and_summary_match_rules()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var active = await org.AddPersonAsync(Ct, "Active Person");
        var ended = await org.AddPersonAsync(
            Ct,
            "Ended Person",
            joiningDate: org.Today.AddDays(-30)
        );
        var cat = await org.AddAssetCategoryAsync("Computers", ct: Ct);
        var type = await org.AddAssetTypeAsync(cat, "Laptop", ct: Ct);
        await org.AddAssetAsync(type, "LT-ACT", "Active Laptop", holder: active, ct: Ct);
        var toRecover = await org.AddAssetAsync(
            type,
            "LT-END",
            "Recover Laptop",
            holder: ended,
            ct: Ct
        );
        var free = await org.AddAssetAsync(type, "LT-AVL", "Spare Laptop", ct: Ct);
        await org.EndEmploymentAsync(ended.Id, org.Today.AddDays(-2), Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);

        await admin.PostAsJsonAsync($"/api/v1/assets/{free.Id}/dispose", new { }, Ct);

        var recovery = await admin.GetFromJsonAsync<PagedResponse<ListAssets.Item>>(
            "/api/v1/assets?holderEnded=true",
            AssetBuilders.Json,
            Ct
        );
        var only = Assert.Single(recovery!.Items);
        Assert.Equal(toRecover.Id, only.Id);
        Assert.True(only.Holder!.EmploymentEnded);

        var summary = await admin.GetFromJsonAsync<AssetsRules.Summary>(
            "/api/v1/assets/summary",
            AssetBuilders.Json,
            Ct
        );
        Assert.Equal(2, summary!.Total);
        Assert.Equal(2, summary.Assigned);
        Assert.Equal(0, summary.Available);
        Assert.Equal(0, summary.Unavailable);
    }
}
