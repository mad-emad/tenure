using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// The two limits on writes inside a demo organization (09-demo.md DEMO-53, DEMO-54), as the
/// application's global rate limiter, which runs after session validation: every <c>POST</c>,
/// <c>PUT</c>, <c>PATCH</c> and <c>DELETE</c> made with a demo session passes the per-minute limit
/// of its organization (<c>demo.rate_limited</c>), then takes one change from the budget
/// (<c>demo.change_budget_used</c>). Requests outside demo organizations pass untouched. The
/// per-minute windows live in this process; there is one replica of the API (DEMO-65).
/// </summary>
public sealed class DemoWriteLimits : PartitionedRateLimiter<HttpContext>
{
    /// <summary>The demo code a refused lease carries to the rejection handler.</summary>
    public static readonly MetadataName<ErrorCode> Refusal = new("tenure.demo-refusal");

    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly PartitionedRateLimiter<Guid>? _writes;
    private readonly DemoBudget _budget;

    public DemoWriteLimits(IOptions<DemoOptions> options, DemoBudget budget)
    {
        _budget = budget;
        var perMinute = options.Value.WritesPerMinute;
        // 0 turns the per-minute limit off; only the test host does that (08-self-hosting.md).
        _writes =
            perMinute == 0
                ? null
                : PartitionedRateLimiter.Create<Guid, Guid>(organizationId =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        organizationId,
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = perMinute,
                            Window = Window,
                            QueueLimit = 0,
                            AutoReplenishment = true,
                        }
                    )
                );
    }

    /// <summary>Adds the limits to the application's rate limiter and their codes to its rejection.</summary>
    public static void AddTo(IServiceCollection services)
    {
        services.AddSingleton<DemoWriteLimits>();
        services
            .AddOptions<RateLimiterOptions>()
            .PostConfigure<DemoWriteLimits>(
                (options, limits) =>
                {
                    options.GlobalLimiter = limits;
                    var others = options.OnRejected;
                    options.OnRejected = async (context, ct) =>
                    {
                        if (context.Lease.TryGetMetadata(Refusal, out var code) && code is not null)
                        {
                            await RejectAsync(context, code);
                        }
                        else if (others is not null)
                        {
                            await others(context, ct);
                        }
                    };
                }
            );
    }

    public override RateLimiterStatistics? GetStatistics(HttpContext resource) => null;

    // A demo write needs the database for its budget, so it always takes the asynchronous path.
    protected override RateLimitLease AttemptAcquireCore(HttpContext resource, int permitCount) =>
        DemoOrganizationOf(resource) is null ? Lease.Granted : Lease.Deferred;

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(
        HttpContext resource,
        int permitCount,
        CancellationToken cancellationToken
    )
    {
        if (DemoOrganizationOf(resource) is not { } organizationId)
        {
            return Lease.Granted;
        }

        if (_writes is not null)
        {
            using var write = _writes.AttemptAcquire(organizationId);
            if (!write.IsAcquired)
            {
                write.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter);
                return new Lease(DemoErrors.RateLimited, retryAfter);
            }
        }

        if (IsExemptFromBudget(resource))
        {
            return Lease.Granted;
        }

        if (!await _budget.TryTakeAsync(organizationId, cancellationToken))
        {
            return new Lease(DemoErrors.ChangeBudgetUsed, null);
        }

        // Before the response starts, so the client never sees an answer whose change is not
        // given back yet.
        resource.Response.OnStarting(async () =>
        {
            if (resource.Response.StatusCode is < 200 or >= 300)
            {
                await _budget.GiveBackAsync(organizationId, CancellationToken.None);
            }
        });
        return Lease.Granted;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _writes?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <summary>The organization of a write made with a demo session, or null.</summary>
    private static Guid? DemoOrganizationOf(HttpContext context)
    {
        if (
            HttpMethods.IsGet(context.Request.Method)
            || HttpMethods.IsHead(context.Request.Method)
            || HttpMethods.IsOptions(context.Request.Method)
        )
        {
            return null;
        }

        var user = context.RequestServices.GetRequiredService<CurrentUser>();
        return user.IsSignedIn && user.IsDemoOrganization
            ? context.RequestServices.GetRequiredService<TenantContext>().OrganizationId
            : null;
    }

    // Start-over, the switch and sign-out never count against the budget (DEMO-54).
    private static bool IsExemptFromBudget(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<DemoBudget.ExemptMarker>() is not null
        || (
            HttpMethods.IsDelete(context.Request.Method)
            && string.Equals(
                context.Request.Path.Value,
                "/api/v1/session",
                StringComparison.Ordinal
            )
        );

    private static Task RejectAsync(OnRejectedContext context, ErrorCode code)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter = DemoRefusal
                .Seconds(retryAfter)
                .ToString(CultureInfo.InvariantCulture);
        }

        return ProblemWriter.WriteAsync(context.HttpContext, code);
    }

    private sealed class Lease(ErrorCode? refusal, TimeSpan? retryAfter) : RateLimitLease
    {
        public static readonly Lease Granted = new(null, null);

        // Not acquired yet: the middleware then asks again through AcquireAsyncCore.
        public static readonly Lease Deferred = new(null, null) { _deferred = true };

        private bool _deferred;

        public override bool IsAcquired => refusal is null && !_deferred;

        public override IEnumerable<string> MetadataNames =>
            refusal is null ? []
            : retryAfter is null ? [Refusal.Name]
            : [Refusal.Name, MetadataName.RetryAfter.Name];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            if (
                refusal is not null
                && string.Equals(metadataName, Refusal.Name, StringComparison.Ordinal)
            )
            {
                metadata = refusal;
                return true;
            }

            if (
                retryAfter is { } wait
                && string.Equals(
                    metadataName,
                    MetadataName.RetryAfter.Name,
                    StringComparison.Ordinal
                )
            )
            {
                metadata = wait;
                return true;
            }

            metadata = null;
            return false;
        }

        // Shared static instances hold nothing to release.
        protected override void Dispose(bool disposing) => base.Dispose(disposing);
    }
}
