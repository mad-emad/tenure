using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Common.Files;

internal sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    // The kinds an owner has at most one of (DM-110).
    private const string SingleKinds =
        "owner_kind IN ('OrganizationLogo','OrganizationHeroImage','MilestoneImage','BoardMemberPicture','CompanyLogo','EmployeePicture','EmployeeDocumentFile')";

    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.Property(f => f.OwnerKind).HasMaxLength(48);
        builder.Property(f => f.FileName).HasMaxLength(StoredFile.FileNameMaxLength);
        builder.Property(f => f.ContentType).HasMaxLength(StoredFile.ContentTypeMaxLength);
        builder.Property(f => f.StorageKey).HasMaxLength(StoredFile.StorageKeyMaxLength);
        builder.ToTable(t => t.HasCheckConstraint("ck_stored_files_size", "size_bytes >= 0"));

        builder.HasIndex(f => new
        {
            f.OrganizationId,
            f.OwnerKind,
            f.OwnerId,
        });
        builder
            .HasIndex(f => new { f.OwnerKind, f.OwnerId })
            .IsUnique()
            .HasFilter(SingleKinds)
            .HasDatabaseName("ux_stored_files_owner_kind_owner_id_single");
        builder
            .HasIndex(f => f.StorageKey)
            .IsUnique()
            .HasFilter("NOT is_sample")
            .HasDatabaseName("ux_stored_files_storage_key_upload");
    }
}
