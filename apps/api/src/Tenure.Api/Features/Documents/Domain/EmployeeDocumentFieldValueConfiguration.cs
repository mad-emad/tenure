using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Tenure.Api.Features.Documents.Domain;

internal sealed class EmployeeDocumentFieldValueConfiguration
    : IEntityTypeConfiguration<EmployeeDocumentFieldValue>
{
    public void Configure(EntityTypeBuilder<EmployeeDocumentFieldValue> builder)
    {
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.Property(v => v.Value).HasMaxLength(EmployeeDocumentFieldValue.ValueMaxLength);
        builder
            .HasOne<EmployeeDocument>()
            .WithMany()
            .HasForeignKey(v => v.EmployeeDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<DocumentTypeField>().WithMany().HasForeignKey(v => v.DocumentTypeFieldId);
        builder
            .HasIndex(v => new { v.EmployeeDocumentId, v.DocumentTypeFieldId })
            .IsUnique()
            .HasDatabaseName("ux_employee_document_field_values_document_field");
    }
}
