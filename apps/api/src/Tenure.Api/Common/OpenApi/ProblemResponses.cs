using System.Globalization;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.OpenApi;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.OpenApi;

/// <summary>
/// Every failure of every operation is documented as <c>application/problem+json</c> with one
/// shared <c>ProblemDetails</c> schema (05-architecture.md §3.5), so the generated client types a
/// hook's error as the problem body instead of <c>void</c> (WEB-17). An operation lists the
/// statuses its typed results and <c>ProducesProblem</c> declare, plus the ones the platform adds
/// from the endpoint's shape (<see cref="PlatformStatuses"/>).
/// </summary>
public static class ProblemResponses
{
    public const string ContentType = "application/problem+json";
    public const string Schema = "ProblemDetails";
    public const string ReferenceSchema = "ProblemReference";

    /// <summary>The operation transformer: the problem body on every 4xx and 5xx response.</summary>
    public static Task Describe(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken ct
    )
    {
        var responses = operation.Responses ?? new OpenApiResponses();
        var statuses = PlatformStatuses(context.Description);
        foreach (var key in responses.Keys)
        {
            if (IsProblemStatus(key))
            {
                statuses.Add(int.Parse(key, CultureInfo.InvariantCulture));
            }
        }

        // Rebuilt in status order, so the document stays byte-identical between builds (API-65).
        var ordered = new OpenApiResponses();
        foreach (var (key, response) in responses.Where(r => !IsProblemStatus(r.Key)))
        {
            ordered[key] = response;
        }

        foreach (var status in statuses)
        {
            ordered[status.ToString(CultureInfo.InvariantCulture)] = new OpenApiResponse
            {
                Description = ReasonPhrases.GetReasonPhrase(status),
                Content = new Dictionary<string, IOpenApiMediaType>(StringComparer.Ordinal)
                {
                    [ContentType] = new OpenApiMediaType
                    {
                        Schema = new OpenApiSchemaReference(Schema, context.Document),
                    },
                },
            };
        }

        operation.Responses = ordered;
        return Task.CompletedTask;
    }

    /// <summary>
    /// The statuses §3.5 gives an endpoint because of its shape, whatever its handler does: 400
    /// when it reads a body or a query string; 401 when a session is required; 403 when its policy
    /// is narrower than "signed in", or when its method is unsafe (the same-origin check of SEC-27
    /// and the demo refusals); 413 and 415 when it reads a body (the body limit of SEC-44, D76); 429
    /// when a rate limit applies; 500 always.
    /// A status the handler raises itself (404, a 409 or 422 rule) comes from its typed results or
    /// its <c>ProducesProblem</c> declaration, because only the handler knows it.
    /// </summary>
    public static SortedSet<int> PlatformStatuses(ApiDescription description)
    {
        var metadata = description.ActionDescriptor.EndpointMetadata;
        var policy = OpenApiConventions.PolicyOf(metadata);
        var sources = description.ParameterDescriptions.Select(p => p.Source).ToList();
        var readsBody = sources.Any(source =>
            source == BindingSource.Body
            || source == BindingSource.Form
            || source == BindingSource.FormFile
        );
        var signedIn = !string.Equals(
            policy,
            OpenApiConventions.Anonymous,
            StringComparison.Ordinal
        );
        var unsafeMethod = SameOrigin.IsUnsafe(description.HttpMethod ?? "");

        var statuses = new SortedSet<int> { StatusCodes.Status500InternalServerError };
        if (readsBody || sources.Contains(BindingSource.Query))
        {
            statuses.Add(StatusCodes.Status400BadRequest);
        }

        if (signedIn)
        {
            statuses.Add(StatusCodes.Status401Unauthorized);
        }

        if (
            unsafeMethod
            || (signedIn && !string.Equals(policy, Policies.SignedIn, StringComparison.Ordinal))
        )
        {
            statuses.Add(StatusCodes.Status403Forbidden);
        }

        if (readsBody)
        {
            statuses.Add(StatusCodes.Status413PayloadTooLarge);
            statuses.Add(StatusCodes.Status415UnsupportedMediaType);
        }

        if (metadata.OfType<EnableRateLimitingAttribute>().Any())
        {
            statuses.Add(StatusCodes.Status429TooManyRequests);
        }

        return statuses;
    }

    /// <summary>
    /// The document transformer: the one problem schema, with the members every problem carries
    /// (<c>type</c>, <c>title</c>, <c>status</c>, <c>code</c>, <c>traceId</c>) and the extensions
    /// of §3.5 that some codes add (<c>errors</c>, <c>field</c>, <c>references</c>,
    /// <c>currentStatus</c>). It replaces the framework's schema of the same name, which
    /// <c>ProducesProblem</c> registers without those members.
    /// </summary>
    public static Task AddSchemas(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken ct
    )
    {
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>(
            StringComparer.Ordinal
        );
        document.Components.Schemas[ReferenceSchema] = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string>(StringComparer.Ordinal) { "entityType", "count" },
            Properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
            {
                ["entityType"] = Text(),
                ["count"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
            },
        };
        document.Components.Schemas[Schema] = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Required = new HashSet<string>(StringComparer.Ordinal)
            {
                "type",
                "title",
                "status",
                ProblemDetailsSetup.CodeKey,
                ProblemDetailsSetup.TraceIdKey,
            },
            Properties = new Dictionary<string, IOpenApiSchema>(StringComparer.Ordinal)
            {
                ["type"] = Text(),
                ["title"] = Text(),
                ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer, Format = "int32" },
                ["detail"] = Text(),
                [ProblemDetailsSetup.CodeKey] = Text(),
                [ProblemDetailsSetup.TraceIdKey] = Text(),
                ["errors"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Object,
                    AdditionalProperties = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = Text(),
                    },
                },
                ["field"] = Text(),
                ["references"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Array,
                    Items = new OpenApiSchemaReference(ReferenceSchema, document),
                },
                ["currentStatus"] = Text(),
            },
        };
        return Task.CompletedTask;
    }

    private static OpenApiSchema Text() => new() { Type = JsonSchemaType.String };

    private static bool IsProblemStatus(string key) => key.Length == 3 && key[0] is '4' or '5';
}
