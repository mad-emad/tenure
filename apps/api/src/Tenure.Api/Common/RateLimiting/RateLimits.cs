using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.RateLimiting;

/// <summary>
/// The rate limits of anonymous routes (04-security.md SEC-29, SEC-30), partitioned by the client
/// address. A rejection answers 429 with <c>Retry-After</c> and <c>common.rate_limited</c>. The
/// demo's own limits are added by the Demo package (09-demo.md).
/// </summary>
public static class RateLimits
{
    public const string SignIn = "sign-in";
    public const string ResetRequest = "reset-request";
    public const string LinkCompletion = "link-completion";
    public const string Setup = "setup";

    public static IServiceCollection AddTenureRateLimits(this IServiceCollection services)
    {
        services.AddSingleton<ClientAddress>();
        services.AddRateLimiter(options =>
        {
            AddFixedWindow(options, SignIn, 10, TimeSpan.FromMinutes(1));
            AddFixedWindow(options, ResetRequest, 5, TimeSpan.FromHours(1));
            // Reset completion, invitation preview and acceptance share one budget (SEC-30, SEC-87).
            AddFixedWindow(options, LinkCompletion, 10, TimeSpan.FromMinutes(1));
            AddFixedWindow(options, Setup, 10, TimeSpan.FromMinutes(1));
            options.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = (
                        (int)Math.Ceiling(retryAfter.TotalSeconds)
                    ).ToString(CultureInfo.InvariantCulture);
                }

                await ProblemWriter.WriteAsync(context.HttpContext, CommonErrors.RateLimited);
            };
        });
        return services;
    }

    private static void AddFixedWindow(
        RateLimiterOptions options,
        string name,
        int permits,
        TimeSpan window
    ) =>
        options.AddPolicy(name, context =>
            RateLimitPartition.GetFixedWindowLimiter(
                context.RequestServices.GetRequiredService<ClientAddress>().Of(context),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permits,
                    Window = window,
                    QueueLimit = 0,
                    AutoReplenishment = true,
                }
            )
        );
}
