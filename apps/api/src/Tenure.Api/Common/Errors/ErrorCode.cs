namespace Tenure.Api.Common.Errors;

/// <summary>
/// One entry of the error catalogue (05-architecture.md §3.5): the code, its HTTP status and the
/// title shown to the person. The status is fixed here, never chosen where the error is raised
/// (API-16).
/// </summary>
public sealed record ErrorCode
{
    private ErrorCode(string code, int status, string title)
    {
        Code = code;
        Status = status;
        Title = title;
    }

    public string Code { get; }

    public int Status { get; }

    public string Title { get; }

    public static ErrorCode Create(string code, int status, string title) =>
        new(code, status, title);

    public static ErrorCode Conflict(string code, string title) =>
        new(code, StatusCodes.Status409Conflict, title);

    public static ErrorCode Rule(string code, string title) =>
        new(code, StatusCodes.Status422UnprocessableEntity, title);

    public override string ToString() => Code;
}
