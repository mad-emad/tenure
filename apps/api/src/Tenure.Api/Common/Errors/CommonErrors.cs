namespace Tenure.Api.Common.Errors;

/// <summary>The platform's <c>common.*</c> codes of the catalogue (05-architecture.md §3.5).</summary>
public static class CommonErrors
{
    public static readonly ErrorCode ValidationFailed = ErrorCode.Create(
        "common.validation_failed",
        StatusCodes.Status400BadRequest,
        "One or more fields are invalid."
    );

    public static readonly ErrorCode MalformedRequest = ErrorCode.Create(
        "common.malformed_request",
        StatusCodes.Status400BadRequest,
        "The request body could not be read."
    );

    public static readonly ErrorCode Unauthenticated = ErrorCode.Create(
        "common.unauthenticated",
        StatusCodes.Status401Unauthorized,
        "You are not signed in."
    );

    public static readonly ErrorCode Forbidden = ErrorCode.Create(
        "common.forbidden",
        StatusCodes.Status403Forbidden,
        "You do not have access to this."
    );

    public static readonly ErrorCode CrossSiteRequest = ErrorCode.Create(
        "common.cross_site_request",
        StatusCodes.Status403Forbidden,
        "The request did not come from this site."
    );

    public static readonly ErrorCode NotFound = ErrorCode.Create(
        "common.not_found",
        StatusCodes.Status404NotFound,
        "This item no longer exists or you no longer have access to it."
    );

    public static readonly ErrorCode Conflict = ErrorCode.Conflict(
        "common.conflict",
        "This value is already used."
    );

    public static readonly ErrorCode InUse = ErrorCode.Conflict(
        "common.in_use",
        "This item is still in use and cannot be deleted."
    );

    public static readonly ErrorCode StateChanged = ErrorCode.Conflict(
        "common.state_changed",
        "This item has changed in the meantime. Reload it and try again."
    );

    public static readonly ErrorCode PayloadTooLarge = ErrorCode.Create(
        "common.payload_too_large",
        StatusCodes.Status413PayloadTooLarge,
        "The request or file is too large."
    );

    public static readonly ErrorCode UnsupportedMediaType = ErrorCode.Create(
        "common.unsupported_media_type",
        StatusCodes.Status415UnsupportedMediaType,
        "This content type is not accepted."
    );

    public static readonly ErrorCode InvalidReference = ErrorCode.Rule(
        "common.invalid_reference",
        "A referenced item does not exist."
    );

    public static readonly ErrorCode FileTypeNotAllowed = ErrorCode.Rule(
        "common.file_type_not_allowed",
        "This type of file is not allowed."
    );

    public static readonly ErrorCode ExportTooLarge = ErrorCode.Rule(
        "common.export_too_large",
        "More than 10,000 rows match. Narrow the filters and export again."
    );

    public static readonly ErrorCode RateLimited = ErrorCode.Create(
        "common.rate_limited",
        StatusCodes.Status429TooManyRequests,
        "Too many requests. Try again in a moment."
    );

    public static readonly ErrorCode InternalError = ErrorCode.Create(
        "common.internal_error",
        StatusCodes.Status500InternalServerError,
        "Something went wrong."
    );

    /// <summary>The code the platform fills in for a response the framework produced (API-17).</summary>
    public static ErrorCode ForStatus(int status) =>
        status switch
        {
            StatusCodes.Status400BadRequest => MalformedRequest,
            StatusCodes.Status401Unauthorized => Unauthenticated,
            StatusCodes.Status403Forbidden => Forbidden,
            StatusCodes.Status404NotFound => NotFound,
            StatusCodes.Status405MethodNotAllowed => NotFound,
            StatusCodes.Status409Conflict => Conflict,
            StatusCodes.Status413PayloadTooLarge => PayloadTooLarge,
            StatusCodes.Status415UnsupportedMediaType => UnsupportedMediaType,
            StatusCodes.Status429TooManyRequests => RateLimited,
            >= 500 => InternalError,
            _ => MalformedRequest,
        };
}
