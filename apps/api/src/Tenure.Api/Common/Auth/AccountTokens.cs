using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Common.Auth;

/// <summary>
/// Issuing an account token (04-security.md SEC-19 to SEC-21), the one way for Identity's
/// self-service reset and People's invitations and reset links: every earlier open token of the
/// same purpose is revoked, not deleted, so only the newest link works. The revocations are saved
/// before the new row, because the open-token index allows one per account and purpose; the
/// caller runs both saves in its transaction.
/// </summary>
public static class AccountTokens
{
    /// <summary>The plain token, shown once in the link, and when it expires.</summary>
    public sealed record Issued(string Token, DateTimeOffset ExpiresAt);

    public static async Task<Issued> IssueAsync(
        AppDbContext db,
        Account account,
        TokenPurpose purpose,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (await RevokeOpenAsync(db, account.Id, purpose, now, ct))
        {
            await db.SaveChangesAsync(ct);
        }

        var (row, plain) = AccountToken.Create(account, purpose, now);
        db.Add(row);
        return new Issued(plain, row.ExpiresAt);
    }

    /// <summary>
    /// Revokes the account's open tokens, of one purpose or, with <c>null</c>, of every purpose, in
    /// the current unit of work; true when there was one.
    /// </summary>
    public static async Task<bool> RevokeOpenAsync(
        AppDbContext db,
        Guid accountId,
        TokenPurpose? purpose,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var open = await db.Set<AccountToken>()
            .Where(t =>
                t.AccountId == accountId
                && (purpose == null || t.Purpose == purpose)
                && t.UsedAt == null
                && t.RevokedAt == null
            )
            .ToListAsync(ct);
        foreach (var token in open)
        {
            token.Revoke(now);
        }

        return open.Count > 0;
    }

    /// <summary>The link of SEC-22: the token sits in the fragment, so no server log sees it.</summary>
    public static string Link(Uri publicUrl, TokenPurpose purpose, string token) =>
        $"{publicUrl.GetLeftPart(UriPartial.Authority)}/{(purpose == TokenPurpose.Invitation ? "activate" : "reset-password")}#token={token}";
}
