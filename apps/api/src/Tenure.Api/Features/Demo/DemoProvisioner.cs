using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Common.Time;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// A demo start and a start-over (09-demo.md §2.3, DEMO-31): the idempotency key, the address
/// limit, a provisioning slot, the global cap, then the organization factory's <c>Demo</c>
/// profile, which creates the organization and the whole story in one transaction (DEMO-02).
/// The HR Admin's session is issued on success.
/// </summary>
public sealed partial class DemoProvisioner(
    AppDbContext db,
    IOrganizationFactory factory,
    DemoStartLimits limits,
    DemoSessions sessions,
    ClientAddress addresses,
    IHttpContextAccessor http,
    IOptions<DemoOptions> options,
    TimeProvider clock,
    ILogger<DemoProvisioner> logger
)
{
    private const string StartKeyIndex = "ux_organizations_demo_start_key";

    /// <summary>The least <c>Retry-After</c> of a refusal at the cap (DEMO-51).</summary>
    public static readonly TimeSpan MinCapacityWait = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Starts a demo for <paramref name="key"/>. With <paramref name="replacing"/>, the visitor's
    /// current demo organization is deleted once every limit has passed (start-over, DEMO-31).
    /// </summary>
    public async Task<
        Results<Created<DemoStartResponse>, Ok<DemoStartResponse>, DemoRefusal>
    > StartAsync(Guid key, string? timeZone, Guid? replacing, CancellationToken ct)
    {
        var startKey = key.ToString("D");
        if (await FindAsync(startKey, ct) is { } existing)
        {
            return await ReplayAsync(existing, ct);
        }

        var context = http.HttpContext
            ?? throw new InvalidOperationException("A demo starts from a request.");
        var start = limits.Reserve(addresses.Of(context));
        if (!start.Allowed)
        {
            return new DemoRefusal(
                DemoErrors.AddressLimit,
                start.RetryAfter,
                DemoRefusal.AddressWait(start.RetryAfter)
            );
        }

        Provisioned outcome = default;
        try
        {
            outcome = await ProvisionAsync(startKey, timeZone, replacing, ct);
        }
        finally
        {
            // Only a successful start counts against the address (DEMO-50).
            if (outcome.Created is null)
            {
                limits.Release(start);
            }
        }

        if (outcome.Refusal is { } refusal)
        {
            return refusal;
        }

        if (outcome.Created is not { } created)
        {
            // A concurrent request with the same key committed first: answer as its replay (DEMO-03).
            return await ReplayAsync(
                await FindAsync(startKey, ct)
                    ?? throw new InvalidOperationException("The demo with this key is gone."),
                ct
            );
        }

        await sessions.EnterAsync(created, DemoPersonKey.HrAdmin, ct);
        return TypedResults.Created("/api/v1/demo", await sessions.DescribeAsync(created, ct));
    }

    /// <summary>Steps 4 to 6 of §2.3: a slot, the cap, then the one transaction of the factory.</summary>
    private async Task<Provisioned> ProvisionAsync(
        string startKey,
        string? timeZone,
        Guid? replacing,
        CancellationToken ct
    )
    {
        using var slot = await limits.TakeSlotAsync(ct);
        if (slot is null)
        {
            return new Provisioned(
                null,
                new DemoRefusal(DemoErrors.Busy, DemoStartLimits.SlotWait)
            );
        }

        // Inside the slot, so two slots exceed the cap by one at most (DEMO-14).
        if (await CapacityRefusalAsync(ct) is { } full)
        {
            return new Provisioned(null, full);
        }

        if (replacing is { } current)
        {
            await factory.DeleteDemoAsync(current, ct);
        }

        try
        {
            return new Provisioned(await CreateAsync(startKey, timeZone, ct), null);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: StartKeyIndex,
                    }
            )
        {
            return new Provisioned(null, null);
        }
    }

    private async Task<Guid> CreateAsync(string startKey, string? timeZone, CancellationToken ct)
    {
        var started = clock.GetUtcNow();
        var timer = clock.GetTimestamp();
        // An unknown or missing zone falls back to UTC instead of failing (DEMO-05).
        var zone = timeZone is { Length: > 0 } && OrgClock.IsKnownZone(timeZone) ? timeZone : "UTC";
        var organization = await factory.CreateAsync(
            OrganizationProfile.Demo,
            new NewOrganization
            {
                Name = DemoStory.OrganizationName,
                TimeZone = zone,
                Currency = DemoStory.Currency,
                DemoEndsAt = started.AddHours(options.Value.LifetimeHours),
                DemoStartKey = startKey,
            },
            ct
        );
        var duration = (long)clock.GetElapsedTime(timer).TotalMilliseconds;
        LogProvisioned(duration);
        return organization.OrganizationId;
    }

    private async Task<Ok<DemoStartResponse>> ReplayAsync(Started existing, CancellationToken ct)
    {
        // A key whose organization has ended is not resumed; the page starts again with a new key.
        if (existing.ExpiresAt <= clock.GetUtcNow())
        {
            throw new DomainException(DemoErrors.Expired);
        }

        await sessions.EnterAsync(existing.Id, DemoPersonKey.HrAdmin, ct);
        return TypedResults.Ok(await sessions.DescribeAsync(existing.Id, ct));
    }

    private async Task<DemoRefusal?> CapacityRefusalAsync(CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var live = db.Set<OrganizationRow>().Where(o => o.IsDemo && o.DemoExpiresAt > now);
        if (await live.CountAsync(ct) < options.Value.MaxLiveOrganizations)
        {
            return null;
        }

        var earliest = await live.MinAsync(o => o.DemoExpiresAt, ct) ?? now;
        var wait = earliest - now;
        return new DemoRefusal(
            DemoErrors.CapacityReached,
            wait < MinCapacityWait ? MinCapacityWait : wait
        );
    }

    // Organizations are a global table: the key lookup needs no organization context.
    private async Task<Started?> FindAsync(string startKey, CancellationToken ct) =>
        await db.Set<OrganizationRow>()
            .AsNoTracking()
            .Where(o => o.IsDemo && o.DemoStartKey == startKey)
            .Select(o => new Started(o.Id, o.DemoExpiresAt!.Value))
            .SingleOrDefaultAsync(ct);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Demo organization provisioned in {DurationMs} ms"
    )]
    private partial void LogProvisioned(long durationMs);

    private sealed record Started(Guid Id, DateTimeOffset ExpiresAt);

    /// <summary>The new organization, a refusal, or neither when the key was taken meanwhile.</summary>
    private readonly record struct Provisioned(Guid? Created, DemoRefusal? Refusal);
}
