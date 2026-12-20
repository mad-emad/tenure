using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The cross-site request defence of 04-security.md SEC-27: every unsafe request to <c>/api</c>,
/// anonymous endpoints included, is refused with <c>403 common.cross_site_request</c> unless it
/// is same-origin. It runs before authentication and before the body is read, so no endpoint,
/// session or validation outcome can answer first.
/// </summary>
public static class SameOrigin
{
    public static IApplicationBuilder UseSameOrigin(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                var request = context.Request;
                if (
                    request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
                    && IsUnsafe(request.Method)
                    && !IsSameOrigin(
                        request,
                        context
                            .RequestServices.GetRequiredService<IOptions<TenureOptions>>()
                            .Value.Origin
                    )
                )
                {
                    await ProblemWriter.WriteAsync(context, CommonErrors.CrossSiteRequest);
                    return;
                }

                await next(context);
            }
        );

    public static bool IsUnsafe(string method) =>
        HttpMethods.IsPost(method)
        || HttpMethods.IsPut(method)
        || HttpMethods.IsPatch(method)
        || HttpMethods.IsDelete(method);

    public static bool IsSameOrigin(HttpRequest request, string publicOrigin)
    {
        if (request.Headers.TryGetValue("Sec-Fetch-Site", out var site))
        {
            // same-site is refused too: sibling subdomains may host other applications.
            return string.Equals(
                site.ToString(),
                "same-origin",
                StringComparison.OrdinalIgnoreCase
            );
        }

        if (request.Headers.Origin is { Count: > 0 } origin)
        {
            return string.Equals(
                origin.ToString().TrimEnd('/'),
                publicOrigin,
                StringComparison.OrdinalIgnoreCase
            );
        }

        // No browser sent this request; such a client carries no victim's cookie.
        return true;
    }
}
