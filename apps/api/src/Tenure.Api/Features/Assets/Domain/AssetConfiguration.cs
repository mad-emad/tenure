using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Domain;

internal sealed class AssetConfiguration : IEntityTypeConfiguration<Asset>
{
    public void Configure(EntityTypeBuilder<Asset> builder)
    {
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Tag).HasMaxLength(Asset.TagMaxLength);
        builder.Property(a => a.Name).HasMaxLength(Asset.NameMaxLength);
        builder
            .Property(a => a.Description)
            .HasMaxLength(Asset.DescriptionMaxLength)
            .HasDefaultValue("");
        builder
            .Property(a => a.Condition)
            .HasDefaultValue(AssetCondition.New)
            .HasSentinel(AssetCondition.New);
        builder
            .Property(a => a.Status)
            .HasDefaultValue(AssetStatus.Available)
            .HasSentinel(AssetStatus.Available);
        builder.HasOne<AssetType>().WithMany().HasForeignKey(a => a.AssetTypeId);
        builder.HasOne<Employee>().WithMany().HasForeignKey(a => a.HolderId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_assets_holder_matches_status",
                "(status = 'Assigned') = (holder_id IS NOT NULL)"
            );
            t.HasCheckConstraint(
                "ck_assets_warranty",
                "warranty_expires_on IS NULL OR warranty_expires_on >= purchased_on"
            );
        });

        builder.HasIndex(a => new { a.OrganizationId, a.Tag }).IsUnique();
    }
}
