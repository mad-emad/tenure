using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Identity.Domain;

/// <summary>
/// A one-time invitation or password-reset token (03-data-model.md DM-36). Only the SHA-256 hash
/// of the token is stored; the token itself exists only in the link (04-security.md SEC-19).
/// </summary>
public sealed class AccountToken : ITenantOwned, IAudited
{
    public const int TokenHashLength = 64;
    public static readonly TimeSpan InvitationLifetime = TimeSpan.FromDays(7);
    public static readonly TimeSpan PasswordResetLifetime = TimeSpan.FromHours(1);

    private AccountToken() { } // for EF Core

    private AccountToken(
        Guid accountId,
        TokenPurpose purpose,
        string tokenHash,
        DateTimeOffset expiresAt
    )
    {
        Id = Guid.CreateVersion7();
        AccountId = accountId;
        Purpose = purpose;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }
    public Guid OrganizationId { get; private set; } // stamped by the save interceptor
    public Guid AccountId { get; private set; }
    public TokenPurpose Purpose { get; private set; }
    public string TokenHash { get; private set; } = "";
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public bool IsOpen => UsedAt is null && RevokedAt is null;

    /// <summary>A new token for the account; returns the row and the plain token for the link.</summary>
    public static (AccountToken Row, string Token) Create(
        Account account,
        TokenPurpose purpose,
        DateTimeOffset now
    )
    {
        // 32 bytes from a cryptographically secure generator, as base64url (43 characters).
        var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        var lifetime =
            purpose == TokenPurpose.Invitation ? InvitationLifetime : PasswordResetLifetime;
        return (new AccountToken(account.Id, purpose, Hash(token), now + lifetime), token);
    }

    /// <summary>Lower-case hex SHA-256 of the token (DM-36).</summary>
    public static string Hash(string token) =>
        Convert
            .ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)))
            .ToLower(CultureInfo.InvariantCulture);

    /// <summary>Open, not expired, and for the given purpose (SEC-24).</summary>
    public bool IsUsableFor(TokenPurpose purpose, DateTimeOffset now) =>
        Purpose == purpose && IsOpen && ExpiresAt > now;

    public void MarkUsed(DateTimeOffset now) => UsedAt = now;

    public void Revoke(DateTimeOffset now)
    {
        if (IsOpen)
        {
            RevokedAt = now;
        }
    }

    /// <summary>The daily clean-up deletes used, revoked and expired tokens (SEC-25).</summary>
    public bool IsSpent(DateTimeOffset now) => !IsOpen || ExpiresAt <= now;
}
