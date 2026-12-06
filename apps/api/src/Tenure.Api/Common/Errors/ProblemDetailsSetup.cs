namespace Tenure.Api.Common.Errors;

/// <summary>
/// The ProblemDetails customization of 05-architecture.md API-17: every problem body carries
/// <c>type</c> <c>about:blank</c>, the catalogue <c>title</c>, a <c>code</c> and a <c>traceId</c>.
/// A response the framework produces gets its code from the status.
/// </summary>
public static class ProblemDetailsSetup
{
    public const string ProblemType = "about:blank";
    public const string CodeKey = "code";
    public const string TraceIdKey = "traceId";

    public static IServiceCollection AddTenureProblemDetails(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                var problem = context.ProblemDetails;
                var status = problem.Status ?? context.HttpContext.Response.StatusCode;
                problem.Status = status;
                if (!problem.Extensions.ContainsKey(CodeKey))
                {
                    var error =
                        problem is HttpValidationProblemDetails
                        && status == StatusCodes.Status400BadRequest
                            ? CommonErrors.ValidationFailed
                            : CommonErrors.ForStatus(status);
                    problem.Extensions[CodeKey] = error.Code;
                    problem.Title = error.Title;
                    // A framework message may name internals; the catalogue title replaces it.
                    problem.Detail = null;
                }

                if (problem is HttpValidationProblemDetails validation)
                {
                    CamelCaseKeys(validation.Errors);
                }

                problem.Type = ProblemType;
                problem.Instance = null;
                problem.Extensions.Remove("requestId");
                problem.Extensions[TraceIdKey] = System.Diagnostics.Activity.Current?.Id
                    ?? context.HttpContext.TraceIdentifier;
            }
        );
        services.AddExceptionHandler<ProblemExceptionHandler>();
        return services;
    }

    // Attribute errors already carry JSON names; errors from IValidatableObject carry the C#
    // member names, so every key is normalised to the camelCase path the client sends (API-20).
    private static void CamelCaseKeys(IDictionary<string, string[]> errors)
    {
        foreach (var key in errors.Keys.ToList())
        {
            var path = JsonNaming.Path(key);
            if (string.Equals(path, key, StringComparison.Ordinal))
            {
                continue;
            }

            var messages = errors[key];
            errors.Remove(key);
            errors[path] = errors.TryGetValue(path, out var existing)
                ? [.. existing, .. messages]
                : messages;
        }
    }
}
