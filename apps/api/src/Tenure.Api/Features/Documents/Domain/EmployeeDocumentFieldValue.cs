using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Documents.Domain;

/// <summary>The value of one custom field on one document (03-data-model.md DM-101, as DM-90).</summary>
public sealed class EmployeeDocumentFieldValue : ITenantOwned, IAudited
{
    public const int ValueMaxLength = 500;

    private EmployeeDocumentFieldValue() { } // for EF Core

    public EmployeeDocumentFieldValue(
        Guid employeeDocumentId,
        Guid documentTypeFieldId,
        string value
    )
    {
        Id = Guid.CreateVersion7();
        EmployeeDocumentId = employeeDocumentId;
        DocumentTypeFieldId = documentTypeFieldId;
        Value = value;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid EmployeeDocumentId { get; private set; }
    public Guid DocumentTypeFieldId { get; private set; }
    public string Value { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }
}
