using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Files;

namespace Tenure.Api.Common.Endpoints;

/// <summary>
/// The request-body limits of 04-security.md SEC-44: 1 MB for every endpoint, 5 MB plus 64 KB of
/// multipart framing on a file upload endpoint, 2 MB on the employee import. A larger body
/// answers <c>413 common.payload_too_large</c>. An endpoint raises its limit with
/// <see cref="AcceptsUpload{TBuilder}"/> or <see cref="AcceptsEmployeeImport{TBuilder}"/>.
/// </summary>
public static class RequestBodyLimits
{
    public const long DefaultBytes = 1024 * 1024;
    public const long UploadBytes = FileContent.MaxBytes + (64 * 1024);
    public const long EmployeeImportBytes = 2 * 1024 * 1024;

    /// <summary>Marks a file upload endpoint: its body may hold one 5 MB file (SEC-44, SEC-54).</summary>
    public static TBuilder AcceptsUpload<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder => builder.WithMetadata(new Limit(UploadBytes));

    /// <summary>Marks the employee import endpoint: its body may hold 2 MB (SEC-44, SEC-55).</summary>
    public static TBuilder AcceptsEmployeeImport<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new Limit(EmployeeImportBytes));

    /// <summary>The limit of the endpoint, or the default for any other request.</summary>
    public static long For(Endpoint? endpoint) =>
        endpoint?.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize
        ?? DefaultBytes;

    /// <summary>
    /// After routing: gives the server the endpoint's limit, so a body that grows past it while
    /// it is read fails with 413, and refuses a declared length over the limit before any byte is
    /// read.
    /// </summary>
    public static IApplicationBuilder UseRequestBodyLimits(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                var limit = For(context.GetEndpoint());
                if (
                    context.Features.Get<IHttpMaxRequestBodySizeFeature>() is
                    { IsReadOnly: false } feature
                )
                {
                    feature.MaxRequestBodySize = limit;
                }

                if (context.Request.ContentLength > limit)
                {
                    await ProblemWriter.WriteAsync(context, CommonErrors.PayloadTooLarge);
                    return;
                }

                await next(context);
            }
        );

    private sealed record Limit(long? MaxRequestBodySize) : IRequestSizeLimitMetadata;
}
