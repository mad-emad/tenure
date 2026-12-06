using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Documents.Domain;

internal sealed class OrganizationDocumentConfiguration
    : IEntityTypeConfiguration<OrganizationDocument>
{
    public void Configure(EntityTypeBuilder<OrganizationDocument> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.Name).HasMaxLength(OrganizationDocument.NameMaxLength);
        builder
            .Property(d => d.Description)
            .HasMaxLength(OrganizationDocument.DescriptionMaxLength)
            .HasDefaultValue("");
        builder.HasOne<DocumentFolder>().WithMany().HasForeignKey(d => d.DocumentFolderId);
    }
}
