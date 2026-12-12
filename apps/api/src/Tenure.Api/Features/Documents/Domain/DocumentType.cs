using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Documents.Domain;

/// <summary>
/// A kind of document people hold, in an Employee folder (03-data-model.md DM-97; the folder's
/// kind is an application rule, DM-159).
/// </summary>
public sealed class DocumentType : ITenantOwned, IAudited
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;

    private DocumentType() { } // for EF Core

    public DocumentType(Guid documentFolderId, string name, string description)
    {
        Id = Guid.CreateVersion7();
        DocumentFolderId = documentFolderId;
        Name = name;
        Description = description;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid DocumentFolderId { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";

    /// <summary>Every employee must hold a valid one (DOC-31, DOC-32).</summary>
    public bool IsMandatory { get; private set; }

    public bool RequiresFile { get; private set; } = true;

    /// <summary>A new document starts Waiting; otherwise Verified.</summary>
    public bool RequiresVerification { get; private set; } = true;

    /// <summary>Documents of this type must have an expiry date; others have none.</summary>
    public bool HasExpiry { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Updates folder, descriptive fields and flags; folder must be an Employee folder (DM-159).</summary>
    public void Change(
        DocumentFolder folder,
        string name,
        string description,
        bool isMandatory,
        bool requiresFile,
        bool requiresVerification,
        bool hasExpiry
    )
    {
        if (folder.Kind != DocumentFolderKind.Employee)
        {
            throw new InvalidRequestException(
                "documentFolderId",
                "Choose an employee document folder."
            );
        }

        DocumentFolderId = folder.Id;
        Name = name;
        Description = description;
        IsMandatory = isMandatory;
        RequiresFile = requiresFile;
        RequiresVerification = requiresVerification;
        HasExpiry = hasExpiry;
    }
}
