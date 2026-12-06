using System.ComponentModel.DataAnnotations;

namespace Tenure.Api.Common.Configuration;

/// <summary><c>Tenure:Email</c>: SMTP, on when a host is set (08-self-hosting.md HOST-71).</summary>
public sealed class EmailOptions : IValidatableObject
{
    public const string Section = "Tenure:Email";

    public string? Host { get; set; }

    [Range(1, 65535, ErrorMessage = "Tenure:Email:Port must be between 1 and 65535")]
    public int Port { get; set; } = 587;

    public EmailSecurity Security { get; set; } = EmailSecurity.StartTls;

    public string? Username { get; set; }

    public string? Password { get; set; }

    public string? From { get; set; }

    public bool IsEnabled => !string.IsNullOrWhiteSpace(Host);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Username) && string.IsNullOrEmpty(Password))
        {
            yield return new ValidationResult(
                "Tenure:Email:Password is required when Tenure:Email:Username is set",
                [nameof(Password)]
            );
        }

        if (IsEnabled && !MimeKit.MailboxAddress.TryParse(From ?? "", out _))
        {
            yield return new ValidationResult(
                "Tenure:Email:From must be an address or 'Name <address>' when Tenure:Email:Host is set",
                [nameof(From)]
            );
        }
    }
}
