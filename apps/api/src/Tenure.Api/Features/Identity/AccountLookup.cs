using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Identity;

/// <summary>
/// The Identity lookups that run before an organization is known (04-security.md ISO-11): sign-in
/// by normalized email (SEC-01, SEC-02), a token by its hash (SEC-24, SEC-87), and the recovery
/// command (SEC-35). Each returns only the ids its caller needs to enter that organization; the
/// caller then works through the ordinary filtered context.
/// </summary>
public sealed class AccountLookup(AppDbContext db)
{
#pragma warning disable RS0030 // ISO-11 allow-list: the organization is what these lookups find
    /// <summary>The account with this email in a non-demo organization (SEC-01).</summary>
    public Task<AccountOwner?> FindForSignInAsync(string email, CancellationToken ct)
    {
        var normalized = Account.Normalize(email);
        return (
            from account in db.Set<Account>().IgnoreQueryFilters()
            join organization in db.Set<OrganizationRow>()
                on account.OrganizationId equals organization.Id
            where account.NormalizedEmail == normalized && !organization.IsDemo
            select new AccountOwner(account.Id, account.OrganizationId, organization.IsDemo)
        ).SingleOrDefaultAsync(ct);
    }

    /// <summary>Every account with this email, demo organizations included (the recovery command).</summary>
    public async Task<IReadOnlyList<AccountOwner>> FindAllByEmailAsync(
        string email,
        CancellationToken ct
    )
    {
        var normalized = Account.Normalize(email);
        return await (
            from account in db.Set<Account>().IgnoreQueryFilters()
            join organization in db.Set<OrganizationRow>()
                on account.OrganizationId equals organization.Id
            where account.NormalizedEmail == normalized
            select new AccountOwner(account.Id, account.OrganizationId, organization.IsDemo)
        ).ToListAsync(ct);
    }

    /// <summary>The token with this hash and its organization (SEC-24).</summary>
    public Task<TokenOwner?> FindTokenAsync(string tokenHash, CancellationToken ct) =>
        (
            from token in db.Set<AccountToken>().IgnoreQueryFilters()
            join organization in db.Set<OrganizationRow>()
                on token.OrganizationId equals organization.Id
            where token.TokenHash == tokenHash
            select new TokenOwner(token.Id, token.OrganizationId, organization.IsDemo)
        ).SingleOrDefaultAsync(ct);
#pragma warning restore RS0030
}
