using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Identity;

/// <summary>The Identity codes of the catalogue (05-architecture.md §3.5).</summary>
public static class IdentityErrors
{
    public static readonly ErrorCode InvalidCredentials = ErrorCode.Create(
        "identity.invalid_credentials",
        StatusCodes.Status401Unauthorized,
        "The email or password is incorrect."
    );

    public static readonly ErrorCode AccessSuspended = ErrorCode.Create(
        "identity.access_suspended",
        StatusCodes.Status403Forbidden,
        "Your access is suspended. Ask an administrator."
    );

    public static readonly ErrorCode EmploymentEnded = ErrorCode.Create(
        "identity.employment_ended",
        StatusCodes.Status403Forbidden,
        "Your employment has ended, so you can no longer sign in."
    );

    public static readonly ErrorCode LinkInvalid = ErrorCode.Create(
        "identity.link_invalid",
        StatusCodes.Status400BadRequest,
        "This link is no longer valid. Ask your administrator for a new one."
    );
}
