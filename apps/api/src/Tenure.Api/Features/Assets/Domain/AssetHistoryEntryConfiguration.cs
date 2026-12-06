using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Assets.Domain;

internal sealed class AssetHistoryEntryConfiguration : IEntityTypeConfiguration<AssetHistoryEntry>
{
    public void Configure(EntityTypeBuilder<AssetHistoryEntry> builder)
    {
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.OldValue).HasMaxLength(AssetHistoryEntry.ValueMaxLength);
        builder.Property(e => e.NewValue).HasMaxLength(AssetHistoryEntry.ValueMaxLength);
        builder
            .Property(e => e.Note)
            .HasMaxLength(AssetHistoryEntry.NoteMaxLength)
            .HasDefaultValue("");
        builder
            .HasOne<Asset>()
            .WithMany()
            .HasForeignKey(e => e.AssetId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Employee>().WithMany().HasForeignKey(e => e.HolderId);
        builder.HasIndex(e => new { e.AssetId, e.OccurredAt }).IsDescending(false, true);
    }
}
