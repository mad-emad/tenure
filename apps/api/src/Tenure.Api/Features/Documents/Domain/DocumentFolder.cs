using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Documents.Domain;

/// <summary>A folder of employee document types or of organization documents (03-data-model.md DM-96).</summary>
public sealed class DocumentFolder : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private DocumentFolder() { } // for EF Core

    public DocumentFolder(DocumentFolderKind kind, string name, string description)
    {
        Id = Guid.CreateVersion7();
        Kind = kind;
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public DocumentFolderKind Kind { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public void Change(string name, string description)
    {
        Name = name;
        Description = description;
    }
}
