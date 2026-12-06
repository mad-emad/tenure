using System.Net;

namespace Tenure.Api.Common.Email;

/// <summary>
/// The two messages of 08-self-hosting.md HOST-71, plain text and HTML. User values are names
/// only and are HTML-encoded (04-security.md SEC-49).
/// </summary>
public static class EmailTemplates
{
    public static Contracts.EmailMessage Invitation(
        string to,
        string personName,
        string organizationName,
        string link
    ) =>
        Build(
            to,
            $"You are invited to {organizationName} on Tenure",
            personName,
            $"{organizationName} invited you to Tenure. Open this link within 7 days to set your password:",
            link
        );

    public static Contracts.EmailMessage PasswordReset(string to, string personName, string link) =>
        Build(
            to,
            "Reset your Tenure password",
            personName,
            "Open this link within 1 hour to choose a new password. If you did not ask for this, you can ignore this email.",
            link
        );

    private static Contracts.EmailMessage Build(
        string to,
        string subject,
        string name,
        string text,
        string link
    )
    {
        var plain = $"Hello {name},\n\n{text}\n\n{link}\n";
        var html =
            $"<p>Hello {WebUtility.HtmlEncode(name)},</p><p>{WebUtility.HtmlEncode(text)}</p>"
            + $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">{WebUtility.HtmlEncode(link)}</a></p>";
        return new Contracts.EmailMessage(to, subject, plain, html);
    }
}
