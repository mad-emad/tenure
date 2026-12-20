namespace Tenure.Api.Common.Hosting;

/// <summary>
/// The API's own response headers (04-security.md SEC-63, ISO-15): no caching of any /api
/// response, nosniff, same-origin referrer, no framing, and a CSP that allows nothing. A route
/// that serves something else (a file, the API reference) sets its own CSP.
/// </summary>
public static class SecurityHeaders
{
    public const string ApiPolicy = "default-src 'none'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(
            (context, next) =>
            {
                context.Response.OnStarting(() =>
                {
                    var headers = context.Response.Headers;
                    headers.XContentTypeOptions = "nosniff";
                    headers["Referrer-Policy"] = "same-origin";
                    headers.XFrameOptions = "DENY";
                    if (!headers.ContainsKey("Content-Security-Policy"))
                    {
                        headers.ContentSecurityPolicy = ApiPolicy;
                    }

                    if (
                        context.Request.Path.StartsWithSegments(
                            "/api",
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    {
                        if (
                            !headers
                                .CacheControl.ToString()
                                .Contains("no-store", StringComparison.Ordinal)
                        )
                        {
                            headers.CacheControl = "no-store";
                        }
                    }

                    return Task.CompletedTask;
                });
                return next(context);
            }
        );
}
