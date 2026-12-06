using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The cross-site request defence of 04-security.md SEC-27, on every <c>/api</c> endpoint for
/// unsafe methods, anonymous ones included.
/// </summary>
public sealed class SameOriginFilter(IOptions<TenureOptions> options) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var request = context.HttpContext.Request;
        if (IsUnsafe(request.Method) && !IsSameOrigin(request, options.Value.Origin))
        {
            throw new DomainException(CommonErrors.CrossSiteRequest);
        }

        return await next(context);
    }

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
