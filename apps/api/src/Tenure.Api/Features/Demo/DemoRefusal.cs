using System.Globalization;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// A demo limit's refusal with its <c>Retry-After</c> header (09-demo.md §7, 05-architecture.md
/// §3.5). It is a result, not an exception, because the exception handler clears the headers.
/// </summary>
public sealed class DemoRefusal(ErrorCode error, TimeSpan? retryAfter, string? detail = null)
    : IResult
{
    public ErrorCode Error { get; } = error;

    public TimeSpan? RetryAfter { get; } = retryAfter;

    public Task ExecuteAsync(HttpContext httpContext)
    {
        if (RetryAfter is { } wait)
        {
            httpContext.Response.Headers.RetryAfter = Seconds(wait)
                .ToString(CultureInfo.InvariantCulture);
        }

        return ProblemWriter.WriteAsync(httpContext, Error, detail);
    }

    /// <summary>
    /// The wait in words for the address limit's page ("You can start another in 23 minutes.",
    /// DEMO-50): the web app reads the problem body, not the <c>Retry-After</c> header.
    /// </summary>
    public static string AddressWait(TimeSpan wait)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes));
        return minutes == 1
            ? "You can start another in 1 minute."
            : string.Create(
                CultureInfo.InvariantCulture,
                $"You can start another in {minutes} minutes."
            );
    }

    /// <summary>Whole seconds, rounded up, at least one.</summary>
    public static int Seconds(TimeSpan wait) => Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));
}
