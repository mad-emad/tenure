using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents;

/// <summary>
/// Read rule for <see cref="FileOwnerKind.OrganizationDocumentFile"/> (02-rules/documents.md
/// DOC-52, 04-security.md SEC-52): anyone signed in to the organization may download it.
/// </summary>
internal sealed class OrganizationDocumentFileReadRule(AppDbContext db) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.OrganizationDocumentFile;

    public Task<bool> CanReadAsync(Guid documentId, CancellationToken ct) =>
        db.Set<OrganizationDocument>().AsNoTracking().AnyAsync(d => d.Id == documentId, ct);
}
