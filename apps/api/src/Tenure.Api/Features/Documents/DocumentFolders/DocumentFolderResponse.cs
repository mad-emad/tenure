using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.DocumentFolders;

public sealed record DocumentFolderResponse(
    Guid Id,
    DocumentFolderKind Kind,
    string Name,
    string Description,
    int ItemCount
);
