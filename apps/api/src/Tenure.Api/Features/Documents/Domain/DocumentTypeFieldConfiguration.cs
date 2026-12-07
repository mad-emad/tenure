using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Documents.Domain;

internal sealed class DocumentTypeFieldConfiguration : IEntityTypeConfiguration<DocumentTypeField>
{
    public void Configure(EntityTypeBuilder<DocumentTypeField> builder)
    {
        builder.Property(f => f.Id).ValueGeneratedNever();
        builder
            .Property(f => f.Name)
            .HasMaxLength(DocumentTypeField.NameMaxLength)
            .UseCollation(ModelConventions.CaseInsensitive);
        builder.Property(f => f.IsMandatory).HasDefaultValue(false);
        builder.Property(f => f.Position).HasDefaultValue(0);
        builder
            .HasOne<DocumentType>()
            .WithMany()
            .HasForeignKey(f => f.DocumentTypeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(f => new { f.DocumentTypeId, f.Name }).IsUnique();
    }
}
