using Microsoft.AspNetCore.Authorization;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The endpoints routing itself selects to refuse a request that matched a route but not its
/// content type (415) or its method (405). They carry no metadata, so without this exemption the
/// deny-all fallback (AUTHZ-01) would answer them 401 or 403 instead of their own status, and a
/// JSON body sent to an upload endpoint could never be told apart from a refused caller.
/// Status-code pages give their bodies the code of 05-architecture.md §3.5.
/// </summary>
internal static class FrameworkRejections
{
    // The display names ASP.NET Core gives the endpoints of AcceptsMatcherPolicy and
    // HttpMethodMatcherPolicy. FrameworkRejectionTests fails if a framework update renames them.
    private static readonly HashSet<string> DisplayNames = new(StringComparer.Ordinal)
    {
        "415 HTTP Unsupported Media Type",
        "405 HTTP Method Not Supported",
    };

    /// <summary>
    /// True only for a framework rejection endpoint: not a route endpoint (every module endpoint
    /// is one), named as the framework names it, and declaring no access of its own.
    /// </summary>
    public static bool Is(Endpoint? endpoint) =>
        endpoint is not null and not RouteEndpoint
        && endpoint.DisplayName is { } name
        && DisplayNames.Contains(name)
        && endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
        && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null;
}
