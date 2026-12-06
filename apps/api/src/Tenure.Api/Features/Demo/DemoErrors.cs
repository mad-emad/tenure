using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// The Demo module's codes of the catalogue (05-architecture.md §3.5). Created by the platform
/// package because session validation (demo.expired), the DemoOrganization policy (demo.only),
/// the upload helper (demo.uploads_disabled) and the password features (demo.feature_disabled)
/// raise them before the Demo module lands; the Demo package owns the file from then on.
/// </summary>
public static class DemoErrors
{
    public static readonly ErrorCode Expired = ErrorCode.Create(
        "demo.expired",
        StatusCodes.Status401Unauthorized,
        "This demo has ended."
    );

    public static readonly ErrorCode Only = ErrorCode.Create(
        "demo.only",
        StatusCodes.Status403Forbidden,
        "This is only available in a demo."
    );

    public static readonly ErrorCode PersonProtected = ErrorCode.Create(
        "demo.person_protected",
        StatusCodes.Status403Forbidden,
        "The demo people cannot be changed this way."
    );

    public static readonly ErrorCode FeatureDisabled = ErrorCode.Create(
        "demo.feature_disabled",
        StatusCodes.Status403Forbidden,
        "Passwords are not used in the demo."
    );

    public static readonly ErrorCode UploadsDisabled = ErrorCode.Create(
        "demo.uploads_disabled",
        StatusCodes.Status403Forbidden,
        "The demo does not accept uploads. Pick a sample file instead."
    );

    public static readonly ErrorCode ChangeBudgetUsed = ErrorCode.Create(
        "demo.change_budget_used",
        StatusCodes.Status403Forbidden,
        "This demo has used all its changes. Start a new demo to keep exploring."
    );

    public static readonly ErrorCode PeopleLimit = ErrorCode.Rule(
        "demo.people_limit",
        "The demo has reached its limit of people."
    );

    public static readonly ErrorCode AddressLimit = ErrorCode.Create(
        "demo.address_limit",
        StatusCodes.Status429TooManyRequests,
        "Too many demos were started from this address. Try again later."
    );

    public static readonly ErrorCode RateLimited = ErrorCode.Create(
        "demo.rate_limited",
        StatusCodes.Status429TooManyRequests,
        "Too many changes in a short time. Wait a moment and try again."
    );

    public static readonly ErrorCode Busy = ErrorCode.Create(
        "demo.busy",
        StatusCodes.Status503ServiceUnavailable,
        "Demos are busy right now. Try again in a moment."
    );

    public static readonly ErrorCode CapacityReached = ErrorCode.Create(
        "demo.capacity_reached",
        StatusCodes.Status503ServiceUnavailable,
        "The demo is at capacity right now. Try again later."
    );
}
