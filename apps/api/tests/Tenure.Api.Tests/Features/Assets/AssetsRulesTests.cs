using System.Globalization;
using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Assets;
using Tenure.Api.Features.Assets.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Tests.Features.Assets;

[Trait("Kind", "Unit")]
public sealed class AssetsRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 6);

    [Fact]
    [Trait("Req", "AST-42")]
    public void Worked_example_summary_excludes_disposed_and_groups_unavailable()
    {
        // AST-42 worked example: 40 assets -> 22 Assigned, 10 Available, 3 UnderMaintenance,
        // 2 Lost, 3 Disposed => Total=37, Available=10, Assigned=22, Unavailable=5. The database
        // sends counts per status and condition; a status in two conditions is two groups.
        (AssetStatus, AssetCondition, int)[] groups =
        [
            (AssetStatus.Assigned, AssetCondition.Good, 20),
            (AssetStatus.Assigned, AssetCondition.Fair, 2),
            (AssetStatus.Available, AssetCondition.New, 10),
            (AssetStatus.UnderMaintenance, AssetCondition.Fair, 3),
            (AssetStatus.Lost, AssetCondition.Poor, 2),
            (AssetStatus.Disposed, AssetCondition.Broken, 3),
        ];

        var summary = AssetsRules.Summarize(groups);

        Assert.Equal(37, summary.Total);
        Assert.Equal(10, summary.Available);
        Assert.Equal(22, summary.Assigned);
        Assert.Equal(5, summary.Unavailable);
        Assert.Equal(10, summary.ByCondition.Single(c => c.Condition == AssetCondition.New).Count);
        Assert.Equal(20, summary.ByCondition.Single(c => c.Condition == AssetCondition.Good).Count);
        Assert.Equal(5, summary.ByCondition.Single(c => c.Condition == AssetCondition.Fair).Count);
        Assert.Equal(2, summary.ByCondition.Single(c => c.Condition == AssetCondition.Poor).Count);
        Assert.Equal(
            0,
            summary.ByCondition.Single(c => c.Condition == AssetCondition.Broken).Count
        );
    }

    [Theory]
    [Trait("Req", "AST-10")]
    [InlineData("2026-12-06", null, null)]
    [InlineData("2026-12-06", "2026-12-06", null)]
    [InlineData("2026-12-07", null, "purchasedOn")]
    [InlineData("2026-12-06", "2026-12-05", "warrantyExpiresOn")]
    public void Purchase_and_warranty_date_rules_validate_against_today(
        string purchased,
        string? warranty,
        string? expectedField
    )
    {
        var result = AssetsRules.ValidateDates(
            DateOnly.Parse(purchased, CultureInfo.InvariantCulture),
            warranty is null ? null : DateOnly.Parse(warranty, CultureInfo.InvariantCulture),
            Today
        );

        Assert.Equal(expectedField, result?.Field);
    }

    [Theory]
    [Trait("Req", "AST-21")]
    [InlineData(null, true)]
    [InlineData("2026-12-06", true)]
    [InlineData("2026-12-07", true)]
    [InlineData("2026-12-05", false)]
    public void Eligible_holder_checks_whether_employment_has_ended(string? endDate, bool expected)
    {
        var date = endDate is null
            ? (DateOnly?)null
            : DateOnly.Parse(endDate, CultureInfo.InvariantCulture);
        Assert.Equal(expected, AssetsRules.IsEligibleHolder(date, Today));
        Assert.Equal(!expected, AssetsRules.HasEmploymentEnded(date, Today));
    }

    [Fact]
    [Trait("Req", "AST-20")]
    public void Entity_transitions_keep_holder_in_sync_with_status()
    {
        var holder = new Employee(
            Guid.CreateVersion7(),
            "EMP-1",
            "Sam",
            Guid.CreateVersion7(),
            Today
        );
        var asset = new Asset(Guid.CreateVersion7(), "LT-01", "Laptop", Today);

        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.HolderId);

        asset.Assign(holder);
        Assert.Equal(AssetStatus.Assigned, asset.Status);
        Assert.Equal(holder.Id, asset.HolderId);

        // Cannot assign an already-assigned asset (AST-21).
        var ex = Assert.Throws<DomainException>(() => asset.Assign(holder));
        Assert.Equal(CommonErrors.StateChanged.Code, ex.Error.Code);

        var (former, prevCondition) = asset.Return(AssetCondition.Fair);
        Assert.Equal(holder.Id, former);
        Assert.Equal(AssetCondition.New, prevCondition);
        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Null(asset.HolderId);
        Assert.Equal(AssetCondition.Fair, asset.Condition);

        // Return when Available is refused.
        Assert.Throws<DomainException>(() => asset.Return());

        // Assigned -> Maintenance auto-returns.
        asset.Assign(holder);
        var (prevStatus, maintFormer) = asset.SendToMaintenance();
        Assert.Equal(AssetStatus.Assigned, prevStatus);
        Assert.Equal(holder.Id, maintFormer);
        Assert.Equal(AssetStatus.UnderMaintenance, asset.Status);
        Assert.Null(asset.HolderId);

        // Back from maintenance -> Available.
        Assert.Equal(AssetStatus.UnderMaintenance, asset.BackFromMaintenance());
        Assert.Equal(AssetStatus.Available, asset.Status);
        Assert.Throws<DomainException>(() => asset.BackFromMaintenance());
    }

    [Theory]
    [Trait("Req", "AST-25")]
    [InlineData(true)]
    [InlineData(false)]
    public void Lost_and_disposed_auto_return_held_assets_and_are_final(bool markLost)
    {
        var holder = new Employee(
            Guid.CreateVersion7(),
            "EMP-1",
            "Sam",
            Guid.CreateVersion7(),
            Today
        );
        var asset = new Asset(Guid.CreateVersion7(), "LT-02", "Laptop", Today);
        asset.Assign(holder);

        var (prev, former) = markLost ? asset.MarkLost() : asset.DisposeAsset();

        Assert.Equal(AssetStatus.Assigned, prev);
        Assert.Equal(holder.Id, former);
        Assert.Equal(markLost ? AssetStatus.Lost : AssetStatus.Disposed, asset.Status);
        Assert.Null(asset.HolderId);

        Assert.Throws<DomainException>(() => asset.Assign(holder));
        Assert.Throws<DomainException>(() => asset.Return());
        Assert.Throws<DomainException>(() => asset.SendToMaintenance());
        Assert.Throws<DomainException>(() => asset.BackFromMaintenance());
        Assert.Throws<DomainException>(() => asset.MarkLost());
        Assert.Throws<DomainException>(() => asset.DisposeAsset());
    }
}
