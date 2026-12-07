using Microsoft.Extensions.Options;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Email;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.People;

/// <summary>
/// How an issued link reached the person (04-security.md SEC-22, 08-self-hosting.md HOST-72):
/// <c>email</c> with no link, or <c>link</c> with the link to copy and its expiry.
/// </summary>
public sealed record LinkDelivery(
    LinkDeliveryKind Delivery,
    string? Link,
    DateTimeOffset? ExpiresAt
)
{
    public static LinkDelivery Emailed() => new(LinkDeliveryKind.Email, null, null);
}

public enum LinkDeliveryKind
{
    Email,
    Link,
}

/// <summary>A link whose token row is in the unit of work, waiting to be delivered after commit.</summary>
public sealed record PendingLink(string Link, DateTimeOffset ExpiresAt, EmailMessage Message);

/// <summary>
/// Issues invitation and password-reset links for an Admin (PPL-20 to PPL-25, SEC-19 to SEC-22)
/// through <see cref="AccountTokens"/>, which revokes every earlier open token of the purpose.
/// The caller runs the saves in its transaction and delivers the link after it commits, so no
/// email carries a link that was never stored.
/// </summary>
public sealed class LinkIssuer(
    AppDbContext db,
    IEmailSender email,
    IOptions<TenureOptions> options,
    TimeProvider clock
)
{
    public async Task<PendingLink> PrepareAsync(
        Employee employee,
        Account account,
        TokenPurpose purpose,
        string organizationName,
        CancellationToken ct
    )
    {
        var issued = await AccountTokens.IssueAsync(db, account, purpose, clock.GetUtcNow(), ct);
        var link = AccountTokens.Link(options.Value.PublicUri, purpose, issued.Token);
        var to = account.Email ?? "";
        var message =
            purpose == TokenPurpose.Invitation
                ? EmailTemplates.Invitation(to, employee.Name, organizationName, link)
                : EmailTemplates.PasswordReset(to, employee.Name, link);
        return new PendingLink(link, issued.ExpiresAt, message);
    }

    /// <summary>
    /// Emails the link when SMTP is configured and the organization is not a demo; otherwise the
    /// Admin is shown it once, to copy (SEC-22, SEC-41, HOST-72).
    /// </summary>
    public async Task<LinkDelivery> DeliverAsync(PendingLink pending, CancellationToken ct) =>
        await email.TrySendAsync(pending.Message, ct)
            ? LinkDelivery.Emailed()
            : new LinkDelivery(LinkDeliveryKind.Link, pending.Link, pending.ExpiresAt);
}
