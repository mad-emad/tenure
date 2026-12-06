using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Errors;

/// <summary>
/// The one exception handler (05-architecture.md API-15, API-18, API-19): a broken rule, a shape
/// error a helper found, an unreadable body, and the database errors of API-18 become their
/// catalogue codes; anything else is logged and answers 500 with the trace id only.
/// </summary>
public sealed partial class ProblemExceptionHandler(
    IProblemDetailsService problems,
    ILogger<ProblemExceptionHandler> logger
) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var problem = await ToProblemAsync(httpContext, exception, cancellationToken);
        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(
                logger,
                exception,
                System.Diagnostics.Activity.Current?.Id ?? httpContext.TraceIdentifier
            );
        }

        httpContext.Response.StatusCode = problem.Status
            ?? StatusCodes.Status500InternalServerError;
        return await problems.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception,
            }
        );
    }

    private static async Task<ProblemDetails> ToProblemAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken ct
    ) =>
        exception switch
        {
            DomainException domain => ProblemWriter.Create(
                domain.Error,
                domain.Detail,
                domain.Extensions
            ),
            InvalidRequestException invalid => ValidationProblem(invalid.Field, invalid.Message),
            BadHttpRequestException bad => ProblemWriter.Create(
                bad.StatusCode switch
                {
                    StatusCodes.Status413PayloadTooLarge => CommonErrors.PayloadTooLarge,
                    StatusCodes.Status415UnsupportedMediaType => CommonErrors.UnsupportedMediaType,
                    _ => CommonErrors.MalformedRequest,
                }
            ),
            DbUpdateConcurrencyException concurrency => await StateChangedAsync(concurrency, ct),
            DbUpdateException { InnerException: PostgresException postgres } update
                when string.Equals(
                    postgres.SqlState,
                    PostgresErrorCodes.UniqueViolation,
                    StringComparison.Ordinal
                ) => Conflict(httpContext, update, postgres),
            DbUpdateException { InnerException: PostgresException postgres }
                when string.Equals(
                    postgres.SqlState,
                    PostgresErrorCodes.ForeignKeyViolation,
                    StringComparison.Ordinal
                ) => ProblemWriter.Create(
                CommonErrors.InUse,
                extensions: new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["references"] = Array.Empty<EntityReference>(),
                }
            ),
            _ => ProblemWriter.Create(CommonErrors.InternalError),
        };

    private static ProblemDetails ValidationProblem(string field, string message)
    {
        var problem = ProblemWriter.Create(CommonErrors.ValidationFailed);
        problem.Extensions["errors"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            [field] = [message],
        };
        return problem;
    }

    // A unique-index violation is 409 common.conflict with the index's field (API-18).
    private static ProblemDetails Conflict(
        HttpContext httpContext,
        DbUpdateException update,
        PostgresException postgres
    )
    {
        var model = (update.Entries.Count > 0 ? update.Entries[0].Context.Model : null)
            ?? httpContext.RequestServices.GetRequiredService<AppDbContext>().Model;
        var field = postgres.ConstraintName is { } constraint
            ? ModelConventions.ConflictField(model, constraint)
            : null;
        return ProblemWriter.Create(
            CommonErrors.Conflict,
            extensions: field is null
                ? null
                : new Dictionary<string, object?>(StringComparer.Ordinal) { ["field"] = field }
        );
    }

    // The second of two decisions changed no row: answer the status as it now stands (API-30).
    private static async Task<ProblemDetails> StateChangedAsync(
        DbUpdateConcurrencyException concurrency,
        CancellationToken ct
    )
    {
        object? currentStatus = null;
        var entry = concurrency.Entries.Count > 0 ? concurrency.Entries[0] : null;
        if (entry?.Metadata.FindProperty(IHasStatus.PropertyName) is { } status)
        {
            var values = await entry.GetDatabaseValuesAsync(ct);
            currentStatus = values?[status] is { } value ? JsonNaming.EnumValue(value) : null;
        }

        return ProblemWriter.Create(
            CommonErrors.StateChanged,
            extensions: new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["currentStatus"] = currentStatus,
            }
        );
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception, trace {TraceId}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string traceId);
}
