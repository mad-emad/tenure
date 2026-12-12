using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Features.Documents.Domain;

/// <summary>A custom field documents of a type carry (03-data-model.md DM-98, as DM-87).</summary>
public sealed class DocumentTypeField : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;

    private DocumentTypeField() { } // for EF Core

    public DocumentTypeField(
        Guid documentTypeId,
        string name,
        CustomFieldType fieldType,
        bool isMandatory,
        int position
    )
    {
        Id = Guid.CreateVersion7();
        DocumentTypeId = documentTypeId;
        Name = name;
        FieldType = fieldType;
        IsMandatory = isMandatory;
        Position = position;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid DocumentTypeId { get; private set; }
    public string Name { get; private set; } = "";
    public CustomFieldType FieldType { get; private set; }
    public bool IsMandatory { get; private set; }

    /// <summary>Display order.</summary>
    public int Position { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(string name, CustomFieldType fieldType, bool isMandatory, int position)
    {
        Name = name;
        FieldType = fieldType;
        IsMandatory = isMandatory;
        Position = position;
    }
}
