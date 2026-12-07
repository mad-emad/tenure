using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Endpoints;

/// <summary>
/// An endpoint that exists only while a condition holds, such as first-run setup (04-security.md
/// SEC-31). The condition is checked after routing and before the body is read or validated, so
/// a closed endpoint answers <c>404 common.not_found</c> to every request, a malformed or invalid
/// body included.
/// </summary>
public static class EndpointGates
{
    /// <summary>Answers 404 unless <paramref name="isOpen"/> holds for the request.</summary>
    public static TBuilder OnlyWhen<TBuilder>(
        this TBuilder builder,
        Func<HttpContext, Task<bool>> isOpen
    )
        where TBuilder : IEndpointConventionBuilder => builder.WithMetadata(new Gate(isOpen));

    public static IApplicationBuilder UseEndpointGates(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                if (
                    context.GetEndpoint()?.Metadata.GetMetadata<Gate>() is { } gate
                    && !await gate.IsOpen(context)
                )
                {
                    await ProblemWriter.WriteAsync(context, CommonErrors.NotFound);
                    return;
                }

                await next(context);
            }
        );

    private sealed record Gate(Func<HttpContext, Task<bool>> IsOpen);
}
