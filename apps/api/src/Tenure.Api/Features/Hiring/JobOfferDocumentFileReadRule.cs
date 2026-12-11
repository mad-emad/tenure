using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Features.Hiring;

/// <summary>
/// Read rule for <see cref="FileOwnerKind.JobOfferDocument"/> (04-security.md SEC-52, HIRE-02):
/// Admins only, provided the owning offer exists in the caller's organization.
/// </summary>
internal sealed class JobOfferDocumentFileReadRule(Access access, AppDbContext db) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.JobOfferDocument;

    public async Task<bool> CanReadAsync(Guid offerId, CancellationToken ct) =>
        access.IsAdmin && await db.Set<JobOffer>().AnyAsync(o => o.Id == offerId, ct);
}
