namespace Tenure.Api.Features.Organization.Settings;

/// <summary>
/// The organization's settings as the Admin's settings page shows them (ORG-02 to ORG-06).
/// <c>CanChangeCurrency</c> is false while any amount exists (ORG-04).
/// </summary>
public sealed record OrganizationSettingsResponse(
    string Name,
    string TimeZone,
    string Currency,
    string EmployeeNumberPrefix,
    int NextEmployeeNumber,
    string? LogoUrl,
    bool CanChangeCurrency
);
