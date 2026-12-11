using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Exits.Domain;

namespace Tenure.Api.Features.Exits;

/// <summary>
/// Read rule for <see cref="FileOwnerKind.ExitRequestAttachment"/> (EXIT-30, EXIT-31, X-62):
/// Admins read any exit attachment; the employee reads only their own resignation's attachments
/// and never a termination's.
/// </summary>
public sealed class ExitAttachmentFileReadRule(AppDbContext db, Access access) : IFileReadRule
{
    public FileOwnerKind OwnerKind => FileOwnerKind.ExitRequestAttachment;

    public async Task<bool> CanReadAsync(Guid ownerId, CancellationToken ct)
    {
        var exit = await db.Set<ExitRequest>()
            .AsNoTracking()
            .Where(e => e.Id == ownerId)
            .Select(e => new { e.EmployeeId, e.Kind })
            .SingleOrDefaultAsync(ct);
        if (exit is null)
        {
            return false;
        }

        return access.IsAdmin
            || (exit.Kind == ExitKind.Resignation && access.IsSelf(exit.EmployeeId));
    }
}
