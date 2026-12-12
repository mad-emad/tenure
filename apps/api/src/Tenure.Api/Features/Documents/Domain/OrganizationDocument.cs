using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Documents.Domain;

/// <summary>
/// A document of the organization itself, in an Organization folder (03-data-model.md DM-104;
/// the folder's kind is an application rule, DM-159).
/// </summary>
public sealed class OrganizationDocument : ITenantOwned, IAudited
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    private OrganizationDocument() { } // for EF Core

    public OrganizationDocument(
        Guid documentFolderId,
        string name,
        string description,
        DateOnly? expiresOn
    )
    {
        Id = Guid.CreateVersion7();
        DocumentFolderId = documentFolderId;
        Name = name;
        Description = description;
        ExpiresOn = expiresOn;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid DocumentFolderId { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public DateOnly? ExpiresOn { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    /// <summary>Updates folder, descriptive fields and expiry; folder must be Organization kind (DM-159).</summary>
    public void Change(DocumentFolder folder, string name, string description, DateOnly? expiresOn)
    {
        if (folder.Kind != DocumentFolderKind.Organization)
        {
            throw new InvalidRequestException(
                "documentFolderId",
                "Choose an organization document folder."
            );
        }

        DocumentFolderId = folder.Id;
        Name = name;
        Description = description;
        ExpiresOn = expiresOn;
    }
}
