using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Assets.Domain;

internal sealed class AssetCategoryConfiguration : IEntityTypeConfiguration<AssetCategory>
{
    public void Configure(EntityTypeBuilder<AssetCategory> builder)
    {
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder
            .Property(c => c.Name)
            .HasMaxLength(AssetCategory.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(c => c.Description)
            .HasMaxLength(AssetCategory.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.HasIndex(c => new { c.OrganizationId, c.Name }).IsUnique();
    }
}
