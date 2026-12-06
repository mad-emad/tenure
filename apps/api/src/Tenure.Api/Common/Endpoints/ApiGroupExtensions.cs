using Tenure.Api.Common.Auth;

namespace Tenure.Api.Common.Endpoints;

public static class ApiGroupExtensions
{
    public const string BasePath = "/api/v1";

    /// <summary>
    /// A route group under <c>/api/v1/{prefix}</c> carrying the module's OpenAPI tag and the
    /// same-origin check for unsafe methods (04-security.md SEC-27).
    /// </summary>
    public static RouteGroupBuilder MapApiGroup(
        this IEndpointRouteBuilder app,
        string prefix,
        string tag
    )
    {
        var group = app.MapGroup($"{BasePath}/{prefix}").WithTags(tag);
        group.AddEndpointFilter<SameOriginFilter>();
        return group;
    }
}
