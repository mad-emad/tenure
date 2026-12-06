namespace Tenure.Api.Common.Errors;

/// <summary>
/// A request whose shape is invalid in a way only a helper can see (an unknown sort key, a page
/// size over 100). It answers 400 <c>common.validation_failed</c> with the field in
/// <c>errors</c> (05-architecture.md §3.5).
/// </summary>
public sealed class InvalidRequestException : Exception
{
    public InvalidRequestException(string field, string message)
        : base(message)
    {
        Field = field;
    }

    public InvalidRequestException()
        : this("", "The request is invalid.") { }

    public InvalidRequestException(string message)
        : this("", message) { }

    public InvalidRequestException(string message, Exception innerException)
        : base(message, innerException)
    {
        Field = "";
    }

    public string Field { get; }
}
