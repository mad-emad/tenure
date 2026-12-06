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
}
