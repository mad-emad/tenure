using Microsoft.AspNetCore.Mvc;

namespace Tenure.Api.Common.Errors;

/// <summary>
/// Writes a catalogue code as ProblemDetails from middleware and authentication events, where
/// no exception can carry it (05-architecture.md §3.5).
/// </summary>
public static class ProblemWriter
{
    public static ProblemDetails Create(
        ErrorCode error,
        string? detail = null,
        IReadOnlyDictionary<string, object?>? extensions = null
    )
    {
        var problem = new ProblemDetails
        {
            Type = ProblemDetailsSetup.ProblemType,
            Title = error.Title,
            Status = error.Status,
            Detail = detail,
        };
        problem.Extensions[ProblemDetailsSetup.CodeKey] = error.Code;
        if (extensions is not null)
        {
            foreach (var (key, value) in extensions)
            {
                problem.Extensions[key] = value;
            }
        }

        return problem;
    }

    public static async Task WriteAsync(HttpContext context, ErrorCode error, string? detail = null)
    {
        context.Response.StatusCode = error.Status;
        var problems = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = Create(error, detail),
            }
        );
    }
}
