namespace Tenure.Api.Features.Identity;

/// <summary>The password rules of 04-security.md SEC-15 that a data annotation cannot express.</summary>
public static class IdentityRules
{
    public const int PasswordMinLength = 10;
    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 254;

    /// <summary>A password equal to the person's own email address, compared case-insensitively, is refused.</summary>
    public static bool IsPasswordAllowed(string password, string? email) =>
        email is null
        || !string.Equals(password.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase);
}
