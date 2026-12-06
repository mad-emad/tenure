using Tenure.Api.Common.Errors;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// The access codes of the catalogue (05-architecture.md §3.5): acting on one's own record, and
/// each module's own-request refusal (04-security.md AUTHZ-10, AUTHZ-14).
/// </summary>
public static class AccessErrors
{
    public static readonly ErrorCode SelfChange = ErrorCode.Create(
        "people.self_change",
        StatusCodes.Status403Forbidden,
        "You cannot make this change to your own record."
    );

    public static readonly ErrorCode AttendanceOwnRequest = OwnRequest(
        "attendance",
        "attendance correction"
    );

    public static readonly ErrorCode LeaveOwnRequest = OwnRequest("leave", "leave request");

    public static readonly ErrorCode ExpensesOwnRequest = OwnRequest("expenses", "expense request");

    public static readonly ErrorCode CompensationOwnRequest = OwnRequest("compensation", "loan");

    public static readonly ErrorCode ExitsOwnRequest = OwnRequest("exits", "exit");

    public static readonly ErrorCode DocumentsOwnRequest = OwnRequest("documents", "document");

    private static ErrorCode OwnRequest(string module, string noun) =>
        ErrorCode.Create(
            $"{module}.own_request",
            StatusCodes.Status403Forbidden,
            $"You cannot decide your own {noun}."
        );
}
