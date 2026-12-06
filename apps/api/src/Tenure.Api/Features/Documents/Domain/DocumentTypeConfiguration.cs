using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Documents.Domain;

internal sealed class DocumentTypeConfiguration : IEntityTypeConfiguration<DocumentType>
{
    public void Configure(EntityTypeBuilder<DocumentType> builder)
    {
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder
            .Property(t => t.Name)
            .HasMaxLength(DocumentType.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(t => t.Description)
            .HasMaxLength(DocumentType.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.Property(t => t.IsMandatory).HasDefaultValue(false);
        builder.Property(t => t.RequiresFile).HasDefaultValue(true).HasSentinel(true);
        builder.Property(t => t.RequiresVerification).HasDefaultValue(true).HasSentinel(true);
        builder.Property(t => t.HasExpiry).HasDefaultValue(false);
        builder.HasOne<DocumentFolder>().WithMany().HasForeignKey(t => t.DocumentFolderId);
        builder.HasIndex(t => new { t.OrganizationId, t.Name }).IsUnique();
    }
}
