namespace Tenure.Api.Common.Endpoints;

public static class ApiGroupExtensions
{
    public const string BasePath = "/api/v1";

    /// <summary>
    /// A route group under <c>/api/v1/{prefix}</c> carrying the module's OpenAPI tag. The
    /// same-origin check of 04-security.md SEC-27 covers every <c>/api</c> path in the pipeline.
    /// </summary>
    public static RouteGroupBuilder MapApiGroup(
        this IEndpointRouteBuilder app,
        string prefix,
        string tag
    )
    {
        return app.MapGroup($"{BasePath}/{prefix}").WithTags(tag);
    }
}
