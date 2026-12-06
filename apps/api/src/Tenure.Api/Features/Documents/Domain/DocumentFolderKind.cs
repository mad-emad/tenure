namespace Tenure.Api.Features.Documents.Domain;

/// <summary>What a document folder holds: document types for people's documents, or the organization's own documents (03-data-model.md DM-96).</summary>
public enum DocumentFolderKind
{
    Employee,
    Organization,
}
