using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// The total changes a demo organization may make in its lifetime (09-demo.md DEMO-54), counted in
/// <c>demo_changes_used</c> on its own row. A write takes one change before it runs, under the
/// organization-row lock, and gives it back when it does not succeed, so the count never passes
/// the budget and holds only successful writes.
/// </summary>
public sealed class DemoBudget(DemoScope scopes)
{
    public const int Changes = 1000;

    /// <summary>Endpoint metadata of the writes the budget leaves out: start-over and the switch.</summary>
    public static readonly ExemptMarker Exempt = new();

    public static int ChangesLeft(int used) => Math.Max(0, Changes - used);

    /// <summary>Takes one change; false when the budget is used up.</summary>
    public Task<bool> TryTakeAsync(Guid organizationId, CancellationToken ct) =>
        ChangeAsync(organizationId, +1, ct);

    /// <summary>Gives back the change of a write that did not succeed.</summary>
    public Task GiveBackAsync(Guid organizationId, CancellationToken ct) =>
        ChangeAsync(organizationId, -1, ct);

    private async Task<bool> ChangeAsync(Guid organizationId, int by, CancellationToken ct)
    {
        await using var scope = await scopes.EnterAsync(organizationId);
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await services.GetRequiredService<RowLocks>().LockOrganizationAsync(ct);
        var organization = await db.CurrentOrganization.SingleOrDefaultAsync(ct);
        if (organization is null)
        {
            return false;
        }

        var used = organization.DemoChangesUsed + by;
        if (used > Changes || used < 0)
        {
            return false;
        }

        // The counter has no entity method: it changes only here, and its column is not edited
        // anywhere else.
        db.Entry(organization).Property(o => o.DemoChangesUsed).CurrentValue = used;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public sealed class ExemptMarker;
}
