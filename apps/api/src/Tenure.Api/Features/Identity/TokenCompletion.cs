using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity;

/// <summary>
/// The token checks shared by reset completion, invitation preview and acceptance (04-security.md
/// SEC-24, SEC-87): the allow-listed lookup by hash, the demo refusal, then inside that
/// organization the token and the account state. Any failed check is the one generic
/// <c>identity.link_invalid</c>. Inside the transaction of <see cref="BeginAsync"/> the token row
/// is locked before it is read, so two completions of one token run one after the other and the
/// second finds it used (SEC-19, TEST-30).
/// </summary>
public sealed class TokenCompletion(
    AccountLookup lookup,
    AppDbContext db,
    TenantContext tenant,
    RowLocks locks,
    CurrentUser user,
    OrgClock clock,
    IPasswordHasher<Account> hasher
)
{
    public async Task<OpenedToken> OpenAsync(
        string token,
        TokenPurpose purpose,
        CancellationToken ct
    )
    {
        var owner = await lookup.FindTokenAsync(AccountToken.Hash(token), ct)
            ?? throw new DomainException(IdentityErrors.LinkInvalid);
        if (owner.IsDemo)
        {
            throw DemoRestrictions.FeatureDisabled();
        }

        tenant.Enter(owner.OrganizationId);
        if (db.Database.CurrentTransaction is not null)
        {
            await locks.LockAsync<AccountToken>(owner.TokenId, ct);
        }

        var found = await (
            from row in db.Set<AccountToken>()
            join account in db.Set<Account>() on row.AccountId equals account.Id
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where row.Id == owner.TokenId
            select new
            {
                row,
                account,
                employee,
            }
        ).SingleAsync(ct);

        var now = clock.Now;
        var accountReady = purpose switch
        {
            // An invitation is for an Invited person whose employment has not ended.
            TokenPurpose.Invitation => found.account.ActivatedAt is null
                && !found.employee.HasEnded(clock.Today),
            // A reset is for an Active, not suspended person with a password (SEC-19, SEC-26).
            _ => found.account.PasswordHash is not null
                && found.account.MaySignIn(found.employee, clock.Today),
        };
        if (!found.row.IsUsableFor(purpose, now) || !accountReady)
        {
            throw new DomainException(IdentityErrors.LinkInvalid);
        }

        // In a flow without a session the actor is the person the token is for (SEC-82).
        user.ActAs(found.employee.Id, found.employee.Name);
        return new OpenedToken(found.row, found.account, found.employee);
    }

    /// <summary>
    /// Opens the transaction a completion runs in; call it before <see cref="OpenAsync"/>, so the
    /// token row is locked and its checks are made inside the lock.
    /// </summary>
    public async Task<IDbContextTransaction> BeginAsync(CancellationToken ct) =>
        await db.Database.BeginTransactionAsync(ct);

    public void SetPassword(OpenedToken opened, string password, string field)
    {
        if (!PasswordRules.IsPasswordAllowed(password, opened.Account.Email))
        {
            throw new InvalidRequestException(field, "The password cannot be your email address.");
        }

        opened.Account.SetPasswordHash(hasher.HashPassword(opened.Account, password));
        opened.Token.MarkUsed(clock.Now);
    }
}
