namespace Tenure.Api.Features.Setup;

/// <summary>The field limits of the setup form (08-self-hosting.md §6.2).</summary>
public static class SetupRules
{
    public const int CodeMaxLength = 64;
    public const int OrganizationNameMinLength = 2;
    public const int OrganizationNameMaxLength = 100;
    public const int CompanyLegalNameMinLength = 2;
    public const int CompanyLegalNameMaxLength = 150;
    public const int AdminNameMaxLength = 100;
    public const int TimeZoneMaxLength = 64;
}
