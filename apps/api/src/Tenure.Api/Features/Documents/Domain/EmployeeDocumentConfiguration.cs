using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Documents.Domain;

internal sealed class EmployeeDocumentConfiguration : IEntityTypeConfiguration<EmployeeDocument>
{
    public void Configure(EntityTypeBuilder<EmployeeDocument> builder)
    {
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder
            .Property(d => d.Status)
            .HasDefaultValue(EmployeeDocumentStatus.Waiting)
            .HasSentinel(EmployeeDocumentStatus.Waiting);
        builder
            .Property(d => d.RejectionReason)
            .HasMaxLength(EmployeeDocument.RejectionReasonMaxLength);
        builder.HasOne<Employee>().WithMany().HasForeignKey(d => d.EmployeeId);
        builder.HasOne<DocumentType>().WithMany().HasForeignKey(d => d.DocumentTypeId);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_employee_documents_decision",
                "(status = 'Waiting') = (decided_at IS NULL)"
            );
            t.HasCheckConstraint(
                "ck_employee_documents_rejection",
                "(status = 'Rejected') = (rejection_reason IS NOT NULL)"
            );
        });

        // At most one waiting document per person and type (DOC-13).
        builder
            .HasIndex(d => new { d.EmployeeId, d.DocumentTypeId })
            .IsUnique()
            .HasFilter("status = 'Waiting'")
            .HasDatabaseName("ux_employee_documents_employee_id_document_type_id_waiting");
        // The filtered index above would replace the foreign-key index (DM-13).
        builder.HasIndex(d => d.EmployeeId, "ix_employee_documents_employee_id");
        builder
            .HasIndex(d => new { d.OrganizationId, d.ExpiresOn })
            .HasFilter("expires_on IS NOT NULL");
        builder.HasIndex(d => new { d.OrganizationId, d.Status });
    }
}
