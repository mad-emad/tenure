using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.Exits;

/// <summary>The Exits module's error codes from 05-architecture.md §3.5.</summary>
public static class ExitsErrors
{
    public static readonly ErrorCode LastDayPassed = ErrorCode.Rule(
        "exits.last_day_passed",
        "The last working day has passed. Edit the date first."
    );
}
