namespace Tenure.Api.Common.Errors;

/// <summary>
/// A broken business rule (05-architecture.md API-15). The exception handler turns it into
/// ProblemDetails with the status stored on the code.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(ErrorCode error, string? detail = null)
        : base(error.Code)
    {
        Error = error;
        Detail = detail;
    }

    public DomainException()
        : this(CommonErrors.InternalError) { }

    public DomainException(string message)
        : this(CommonErrors.InternalError, message) { }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
        Error = CommonErrors.InternalError;
    }

    public ErrorCode Error { get; }

    public string? Detail { get; }

    /// <summary>The extra ProblemDetails members of §3.5 (<c>field</c>, <c>references</c>, <c>currentStatus</c>, <c>errors</c>).</summary>
    public IReadOnlyDictionary<string, object?> Extensions { get; private init; } =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>409 <c>common.conflict</c>: a unique value is taken; <paramref name="field"/> is its camelCase name (X-44).</summary>
    public static DomainException Taken(string field) =>
        new(CommonErrors.Conflict)
        {
            Extensions = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["field"] = field,
            },
        };

    /// <summary>
    /// A module's rule code that names the request member it is about, in camelCase, so the form
    /// shows it on that field (02-rules/attendance.md ATT-51, 05-architecture.md WEB-26).
    /// </summary>
    public static DomainException ForField(ErrorCode error, string field) =>
        new(error)
        {
            Extensions = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["field"] = field,
            },
        };

    /// <summary>409 <c>common.in_use</c> with the non-zero reference counts (X-32).</summary>
    public static DomainException InUse(IReadOnlyList<EntityReference> references) =>
        new(CommonErrors.InUse)
        {
            Extensions = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["references"] = references,
            },
        };

    /// <summary>409 <c>common.state_changed</c> with the record's status as it now stands (X-43).</summary>
    public static DomainException StateChanged(object currentStatus) =>
        new(CommonErrors.StateChanged)
        {
            Extensions = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["currentStatus"] = currentStatus,
            },
        };

    /// <summary>422 <c>common.invalid_reference</c> naming the body member that did not resolve (ISO-13).</summary>
    public static DomainException InvalidReference(string field) =>
        new(CommonErrors.InvalidReference)
        {
            Extensions = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["errors"] = new Dictionary<string, string[]>(StringComparer.Ordinal)
                {
                    [field] = ["The referenced item does not exist."],
                },
            },
        };
}
