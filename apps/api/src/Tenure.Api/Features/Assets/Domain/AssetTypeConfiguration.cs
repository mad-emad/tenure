using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Assets.Domain;

internal sealed class AssetTypeConfiguration : IEntityTypeConfiguration<AssetType>
{
    public void Configure(EntityTypeBuilder<AssetType> builder)
    {
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder
            .Property(t => t.Name)
            .HasMaxLength(AssetType.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(t => t.Description)
            .HasMaxLength(AssetType.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.Property(t => t.Icon).HasMaxLength(AssetType.IconMaxLength).HasDefaultValue("");
        builder.Property(t => t.Color).HasDefaultValue(TagColor.Blue).HasSentinel(TagColor.Blue);
        builder.HasOne<AssetCategory>().WithMany().HasForeignKey(t => t.AssetCategoryId);
        // A type's name is unique within its category (AST-02).
        builder.HasIndex(t => new { t.AssetCategoryId, t.Name }).IsUnique();
    }
}
