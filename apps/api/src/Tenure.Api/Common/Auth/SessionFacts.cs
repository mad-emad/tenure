namespace Tenure.Api.Common.Auth;

/// <summary>The facts session validation loads for each request (04-security.md SEC-10).</summary>
internal sealed record SessionFacts(
    Guid EmployeeId,
    string DisplayName,
    string Email,
    bool IsAdmin,
    bool HasCompensationPermission,
    string TimeZone,
    bool IsDemoOrganization,
    DateTimeOffset? DemoEndsAt
);
