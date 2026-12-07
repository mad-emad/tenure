namespace Tenure.Api.Common.Hosting;

/// <summary>
/// One <c>Information</c> line per request, signed in or not, once the response has been sent:
/// the method, the matched route template, the status code and the duration
/// (08-self-hosting.md HOST-86). Never the path's values, the query string, the body, cookies or
/// headers; a request that matched no route is logged with the template <c>-</c>.
/// </summary>
public static partial class RequestLog
{
    public const string Category = "Tenure.Request";

    public static IApplicationBuilder UseRequestLog(this IApplicationBuilder app) =>
        app.Use(
            (context, next) =>
            {
                var clock = context.RequestServices.GetRequiredService<TimeProvider>();
                var started = clock.GetTimestamp();
                context.Response.OnCompleted(() =>
                {
                    var logger = context
                        .RequestServices.GetRequiredService<ILoggerFactory>()
                        .CreateLogger(Category);
                    var elapsed = (long)clock.GetElapsedTime(started).TotalMilliseconds;
                    var route = RouteOf(context);
                    LogRequest(
                        logger,
                        context.Request.Method,
                        route,
                        context.Response.StatusCode,
                        elapsed
                    );
                    return Task.CompletedTask;
                });
                return next(context);
            }
        );

    private static string RouteOf(HttpContext context) =>
        context.GetEndpoint() is RouteEndpoint { RoutePattern.RawText: { } template }
            ? "/" + template.Trim('/')
            : "-";

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "{Method} {Route} answered {StatusCode} in {ElapsedMilliseconds} ms"
    )]
    private static partial void LogRequest(
        ILogger logger,
        string method,
        string route,
        int statusCode,
        long elapsedMilliseconds
    );
}
