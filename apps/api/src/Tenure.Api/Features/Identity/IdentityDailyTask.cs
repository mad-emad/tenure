using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Identity;

/// <summary>Deletes account tokens that are used, revoked or expired (04-security.md SEC-25).</summary>
public sealed class IdentityDailyTask(AppDbContext db, TimeProvider clock) : IDailyTask
{
    public async Task RunAsync(
        Guid organizationId,
        DateOnly organizationToday,
        CancellationToken ct
    )
    {
        var now = clock.GetUtcNow();
        var spent = await db.Set<AccountToken>()
            .Where(t => t.UsedAt != null || t.RevokedAt != null || t.ExpiresAt <= now)
            .ToListAsync(ct);
        if (spent.Count == 0)
        {
            return;
        }

        db.RemoveRange(spent);
        await db.SaveChangesAsync(ct);
    }
}
