using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Setup;

/// <summary>The Setup codes of the catalogue (05-architecture.md §3.5).</summary>
public static class SetupErrors
{
    public static readonly ErrorCode InvalidCode = ErrorCode.Create(
        "setup.invalid_code",
        StatusCodes.Status403Forbidden,
        "The setup code is incorrect. Find it in the API log."
    );
}
