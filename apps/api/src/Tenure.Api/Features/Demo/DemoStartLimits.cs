using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// The two in-memory limits of a demo start (09-demo.md DEMO-50, DEMO-52): successful starts per
/// visitor address in a rolling hour, and the provisioning slots. Both live in this process, so a
/// restart forgets them; there is one replica of the API (DEMO-65), and a second replica would
/// need both moved to the database.
/// </summary>
public sealed class DemoStartLimits : IDisposable
{
    public static readonly TimeSpan AddressWindow = TimeSpan.FromHours(1);
    public static readonly TimeSpan SlotWait = TimeSpan.FromSeconds(15);
    public const int SlotQueue = 20;

    private readonly Dictionary<string, List<DateTimeOffset>> _starts = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();
    private readonly ConcurrencyLimiter _slots;
    private readonly int _startsPerHour;
    private readonly TimeProvider _clock;

    public DemoStartLimits(IOptions<DemoOptions> options, TimeProvider clock)
    {
        _clock = clock;
        _startsPerHour = options.Value.StartsPerAddressPerHour;
        _slots = new ConcurrencyLimiter(
            new ConcurrencyLimiterOptions
            {
                PermitLimit = options.Value.ConcurrentProvisionings,
                QueueLimit = SlotQueue,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            }
        );
    }

    /// <summary>
    /// Takes one of the address's starts for this hour, or returns how long until the oldest one
    /// leaves the window. A start that does not succeed gives its place back with <see cref="Release"/>,
    /// so only successful starts count (DEMO-50).
    /// </summary>
    public AddressStart Reserve(string address)
    {
        var now = _clock.GetUtcNow();
        lock (_gate)
        {
            // Addresses whose starts have all left the window are forgotten, so the table holds
            // only the last hour's visitors.
            foreach (var (known, times) in _starts)
            {
                times.RemoveAll(t => t <= now - AddressWindow);
                if (times.Count == 0)
                {
                    _starts.Remove(known);
                }
            }

            var starts = _starts.TryGetValue(address, out var list) ? list : _starts[address] = [];
            if (starts.Count >= _startsPerHour)
            {
                var retryAfter = starts.Min() + AddressWindow - now;
                return new AddressStart(address, null, retryAfter);
            }

            starts.Add(now);
            return new AddressStart(address, now, TimeSpan.Zero);
        }
    }

    public void Release(AddressStart start)
    {
        if (start.At is not { } at)
        {
            return;
        }

        lock (_gate)
        {
            if (_starts.TryGetValue(start.Address, out var starts))
            {
                starts.Remove(at);
                if (starts.Count == 0)
                {
                    _starts.Remove(start.Address);
                }
            }
        }
    }

    /// <summary>
    /// Waits up to 15 seconds, behind at most 20 others, for one of the provisioning slots
    /// (DEMO-52); null when none came free.
    /// </summary>
    public async Task<RateLimitLease?> TakeSlotAsync(CancellationToken ct)
    {
        using var timeout = new CancellationTokenSource(SlotWait, _clock);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeout.Token);
        try
        {
            var lease = await _slots.AcquireAsync(1, linked.Token);
            if (lease.IsAcquired)
            {
                return lease;
            }

            lease.Dispose();
            return null;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
    }

    public void Dispose() => _slots.Dispose();
}

/// <summary>A place taken in an address's hour (<see cref="At"/>), or the wait until one frees up.</summary>
public sealed record AddressStart(string Address, DateTimeOffset? At, TimeSpan RetryAfter)
{
    public bool Allowed => At is not null;
}
