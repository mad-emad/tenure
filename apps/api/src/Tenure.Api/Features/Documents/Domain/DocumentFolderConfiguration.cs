using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Documents.Domain;

internal sealed class DocumentFolderConfiguration : IEntityTypeConfiguration<DocumentFolder>
{
    public void Configure(EntityTypeBuilder<DocumentFolder> builder)
    {
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder
            .Property(f => f.Name)
            .HasMaxLength(DocumentFolder.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder
            .Property(f => f.Description)
            .HasMaxLength(DocumentFolder.DescriptionMaxLength)
            .HasDefaultValue("");
        builder
            .HasIndex(f => new
            {
                f.OrganizationId,
                f.Kind,
                f.Name,
            })
            .IsUnique();
    }
}
