namespace Tenure.Api.Common.Endpoints;

public static class ApiGroupExtensions
{
    public const string BasePath = "/api/v1";

    /// <summary>A route group under <c>/api/v1/{prefix}</c> carrying the module's OpenAPI tag.</summary>
    public static RouteGroupBuilder MapApiGroup(
        this IEndpointRouteBuilder app,
        string prefix,
        string tag
    ) => app.MapGroup($"{BasePath}/{prefix}").WithTags(tag);
}
