using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

/// <summary>
/// A transaction held open in a test organization, to make a request wait on a row lock at a
/// known point: take a lock, start the request, wait until the database reports it blocked by this
/// transaction, change the row, then commit and let the request go on. This proves the order of a
/// handler's lock and its re-read (HIRE-44, HIRE-05) without depending on timing.
/// </summary>
internal sealed class HeldTransaction : IAsyncDisposable
{
    private static readonly TimeSpan BlockedWithin = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(50);

    private readonly AsyncServiceScope _scope;
    private readonly IDisposable _entered;
    private readonly IDbContextTransaction _transaction;

    private HeldTransaction(
        AsyncServiceScope scope,
        IDisposable entered,
        AppDbContext db,
        IDbContextTransaction transaction
    )
    {
        _scope = scope;
        _entered = entered;
        Db = db;
        _transaction = transaction;
    }

    public AppDbContext Db { get; }

    public RowLocks Locks => _scope.ServiceProvider.GetRequiredService<RowLocks>();

    public static async Task<HeldTransaction> BeginAsync(TestOrganization org, CancellationToken ct)
    {
        var scope = org.Api.Services.CreateAsyncScope();
        var entered = scope.ServiceProvider.GetRequiredService<TenantContext>().Enter(org.Id);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var transaction = await db.Database.BeginTransactionAsync(ct);
        return new HeldTransaction(scope, entered, db, transaction);
    }

    /// <summary>
    /// True once another session waits on a lock this transaction holds; false when none does
    /// within the time limit, which means the request under test took no conflicting lock.
    /// </summary>
    public async Task<bool> WaitUntilBlockingAsync(CancellationToken ct)
    {
        var holder = ((NpgsqlConnection)Db.Database.GetDbConnection()).ProcessID;
        await using var probe = new NpgsqlConnection(await TestDatabase.SharedAsync());
        await probe.OpenAsync(ct);
        for (var waited = TimeSpan.Zero; waited < BlockedWithin; waited += PollEvery)
        {
            await using var count = new NpgsqlCommand(
                "SELECT count(*) FROM pg_stat_activity WHERE @holder = ANY(pg_blocking_pids(pid))",
                probe
            );
            count.Parameters.AddWithValue("holder", holder);
            if ((long)(await count.ExecuteScalarAsync(ct))! > 0)
            {
                return true;
            }

            await Task.Delay(PollEvery, ct);
        }

        return false;
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        await Db.SaveChangesAsync(ct);
        await _transaction.CommitAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.DisposeAsync();
        _entered.Dispose();
        await _scope.DisposeAsync();
    }
}
