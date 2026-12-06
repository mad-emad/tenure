using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Identity;

/// <summary>
/// Issuing an account token (04-security.md SEC-19 to SEC-21): every earlier open token of the
/// same purpose is revoked, not deleted, so only the newest link works. The revocations are saved
/// before the new row, because the open-token index allows one per account and purpose; the
/// caller runs both saves in its transaction.
/// </summary>
public static class AccountTokens
{
    public static async Task<string> IssueAsync(
        AppDbContext db,
        Account account,
        TokenPurpose purpose,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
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
        return plain;
    }

    /// <summary>The link of SEC-22: the token sits in the fragment, so no server log sees it.</summary>
    public static string Link(Uri publicUrl, TokenPurpose purpose, string token) =>
        $"{publicUrl.GetLeftPart(UriPartial.Authority)}/{(purpose == TokenPurpose.Invitation ? "activate" : "reset-password")}#token={token}";
}
