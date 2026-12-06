namespace Tenure.Api.Common.Auth;

/// <summary>
/// The password and email limits of 04-security.md SEC-15, shared by Identity and first-run setup
/// (SEC-33), so neither module references the other (05-architecture.md API-07).
/// </summary>
public static class PasswordRules
{
    public const int PasswordMinLength = 10;
    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 254;

    /// <summary>A password equal to the person's own email address, compared case-insensitively, is refused.</summary>
    public static bool IsPasswordAllowed(string password, string? email) =>
        email is null
        || !string.Equals(password.Trim(), email.Trim(), StringComparison.OrdinalIgnoreCase);
}
