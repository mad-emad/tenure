using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The row locks and the employee-number counter (03-data-model.md DM-151 to DM-153, DM-157,
/// DM-161) and first-run setup's advisory lock (04-security.md SEC-33). EF Core has no
/// <c>FOR UPDATE</c> or <c>UPDATE … RETURNING</c>, so this file is one of the two with
/// hand-written SQL (05-architecture.md API-34); every statement is parameterized and filtered
/// on the entered organization (ISO-15), except the advisory lock, which touches no row. Each
/// call must run inside a transaction.
/// </summary>
public sealed class RowLocks(AppDbContext db, TenantContext tenant)
{
    // Any fixed 64-bit value; it only has to be the same in every process (SEC-33).
    private const long SetupLockKey = 0x54_65_6E_75_72_65_01;

#pragma warning disable RS0030 // the allow-listed hand-written SQL of API-34 and ISO-11, parameterized and filtered on the entered organization
    /// <summary>Locks the organization's row (DM-151, DM-152).</summary>
    public Task LockOrganizationAsync(CancellationToken ct)
    {
        var organizationId = Entered;
        return db
            .Database.SqlQuery<Guid>(
                $"SELECT id AS \"Value\" FROM organizations WHERE id = {organizationId} FOR UPDATE"
            )
            .ToListAsync(ct);
    }

    /// <summary>
    /// Locks one tenant row of <typeparamref name="T"/> (an employee for DM-157 and DM-161, a
    /// candidate for HIRE-44); several are locked in ascending id order. The table name comes from
    /// the model, never from input.
    /// </summary>
    public async Task LockAsync<T>(IEnumerable<Guid> ids, CancellationToken ct)
        where T : class, ITenantOwned
    {
        var table = db.Model.FindEntityType(typeof(T))?.GetTableName()
            ?? throw new InvalidOperationException($"{typeof(T).Name} is not mapped.");
        var organizationId = Entered;
        foreach (var id in ids.Distinct().Order())
        {
#pragma warning disable EF1003 // the table name comes from the EF model, never from input; the values are parameters
            await db
                .Database.SqlQueryRaw<Guid>(
                    "SELECT id AS \"Value\" FROM \""
                        + table
                        + "\" WHERE id = {0} AND organization_id = {1} FOR UPDATE",
                    id,
                    organizationId
                )
                .ToListAsync(ct);
#pragma warning restore EF1003
        }
    }

    public Task LockAsync<T>(Guid id, CancellationToken ct)
        where T : class, ITenantOwned => LockAsync<T>([id], ct);

    /// <summary>Allocates the next employee number of the entered organization (DM-153).</summary>
    public async Task<string> NextEmployeeNumberAsync(CancellationToken ct)
    {
        var organizationId = Entered;
        var allocated = await db
            .Database.SqlQuery<Allocated>(
                $"""
                UPDATE organizations SET next_employee_number = next_employee_number + 1
                WHERE id = {organizationId}
                RETURNING employee_number_prefix AS "Prefix", next_employee_number - 1 AS "Counter"
                """
            )
            .ToListAsync(ct);
        var row = allocated.Single();
        return Organization.FormatEmployeeNumber(row.Prefix, row.Counter);
    }

    /// <summary>First-run setup's transaction lock with a fixed key (SEC-33); no organization exists yet.</summary>
    public Task TakeSetupLockAsync(CancellationToken ct) =>
        db
            .Database.SqlQuery<int>(
                $"SELECT 1 AS \"Value\" FROM (SELECT pg_advisory_xact_lock({SetupLockKey})) AS l"
            )
            .ToListAsync(ct);
#pragma warning restore RS0030

    private Guid Entered =>
        tenant.OrganizationId
        ?? throw new InvalidOperationException("Row locks need an entered organization.");

    private sealed record Allocated(string Prefix, int Counter);
}
