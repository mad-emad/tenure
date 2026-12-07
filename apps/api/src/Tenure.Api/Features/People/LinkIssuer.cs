using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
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
/// Issues invitation and password-reset links for an Admin (PPL-20 to PPL-25, SEC-19 to SEC-22):
/// every earlier open token of the same purpose is revoked, not deleted, so only the newest link
/// works. The revocations are saved before the new row, because the open-token index allows one
/// per account and purpose; the caller runs both saves in its transaction and delivers the link
/// after it commits, so no email carries a link that was never stored.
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
        var now = clock.GetUtcNow();
        var open = await db.Set<AccountToken>()
            .Where(t =>
                t.AccountId == account.Id
                && t.Purpose == purpose
                && t.UsedAt == null
                && t.RevokedAt == null
            )
            .ToListAsync(ct);
        if (open.Count > 0)
        {
            foreach (var token in open)
            {
                token.Revoke(now);
            }

            await db.SaveChangesAsync(ct);
        }

        var (row, plain) = AccountToken.Create(account, purpose, now);
        db.Add(row);
        var link = LinkFor(purpose, plain);
        var to = account.Email ?? "";
        var message =
            purpose == TokenPurpose.Invitation
                ? EmailTemplates.Invitation(to, employee.Name, organizationName, link)
                : EmailTemplates.PasswordReset(to, employee.Name, link);
        return new PendingLink(link, row.ExpiresAt, message);
    }

    /// <summary>
    /// Emails the link when SMTP is configured and the organization is not a demo; otherwise the
    /// Admin is shown it once, to copy (SEC-22, SEC-41, HOST-72).
    /// </summary>
    public async Task<LinkDelivery> DeliverAsync(PendingLink pending, CancellationToken ct) =>
        await email.TrySendAsync(pending.Message, ct)
            ? LinkDelivery.Emailed()
            : new LinkDelivery(LinkDeliveryKind.Link, pending.Link, pending.ExpiresAt);

    // SEC-22: the token sits in the fragment, so no server log sees it.
    private string LinkFor(TokenPurpose purpose, string token) =>
        $"{options.Value.Origin}/{(purpose == TokenPurpose.Invitation ? "activate" : "reset-password")}#token={token}";
}
