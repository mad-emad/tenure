using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents;

/// <summary>
/// Read rule for <see cref="FileOwnerKind.EmployeeDocumentFile"/> (02-rules/documents.md DOC-40
/// to DOC-42, 04-security.md SEC-52): Admins and the document's owner may download it; managers
/// never may.
/// </summary>
internal sealed class EmployeeDocumentFileReadRule(Access access, AppDbContext db) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.EmployeeDocumentFile;

    public async Task<bool> CanReadAsync(Guid documentId, CancellationToken ct)
    {
        var owner = await db.Set<EmployeeDocument>()
            .AsNoTracking()
            .Where(d => d.Id == documentId)
            .Select(d => (Guid?)d.EmployeeId)
            .SingleOrDefaultAsync(ct);

        return owner is { } employeeId && (access.IsAdmin || access.IsSelf(employeeId));
    }
}
