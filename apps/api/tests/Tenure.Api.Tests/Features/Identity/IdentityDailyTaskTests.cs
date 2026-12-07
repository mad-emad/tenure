using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Identity;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Identity;

/// <summary>
/// Identity's daily task deletes the tokens that are used, revoked or expired, and keeps the open
/// ones and other organizations' rows (04-security.md SEC-25).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class IdentityDailyTaskTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "SEC-25")]
    public async Task Spent_tokens_are_deleted_and_open_ones_kept()
    {
        var api = await host.ApiAsync();
        var organization = await TestOrganization.CreateAsync(api, Ct);
        var other = await TestOrganization.CreateAsync(api, Ct);
        var person = await organization.AddPersonAsync(Ct);
        // One open token per account and purpose, so the expired one belongs to someone else.
        var lapsed = await organization.AddPersonAsync(Ct, "Lou Lapsed");
        var stranger = await other.AddPersonAsync(Ct);
        var now = api.Clock.GetUtcNow();
        var open = await AddTokenAsync(organization, person, now, _ => { });
        var used = await AddTokenAsync(organization, person, now, t => t.MarkUsed(now));
        var revoked = await AddTokenAsync(organization, person, now, t => t.Revoke(now));
        var expired = await AddTokenAsync(
            organization,
            lapsed,
            now - AccountToken.PasswordResetLifetime,
            _ => { }
        );
        var elsewhere = await AddTokenAsync(other, stranger, now, t => t.MarkUsed(now));

        await RunAsync(organization);

        Assert.Equal([open], await TokensOfAsync(organization));
        Assert.DoesNotContain(used, await TokensOfAsync(organization));
        Assert.DoesNotContain(revoked, await TokensOfAsync(organization));
        Assert.DoesNotContain(expired, await TokensOfAsync(organization));
        Assert.Equal([elsewhere], await TokensOfAsync(other));
    }

    private static async Task RunAsync(TestOrganization organization)
    {
        await using var scope = organization.Api.Services.CreateAsyncScope();
        using var entered = scope
            .ServiceProvider.GetRequiredService<TenantContext>()
            .Enter(organization.Id);
        var task = scope
            .ServiceProvider.GetServices<IDailyTask>()
            .OfType<IdentityDailyTask>()
            .Single();
        await task.RunAsync(organization.Id, organization.Today, Ct);
    }

    private static async Task<Guid> AddTokenAsync(
        TestOrganization organization,
        TestPerson person,
        DateTimeOffset issuedAt,
        Action<AccountToken> change
    )
    {
        var id = Guid.Empty;
        await organization.WriteAsync(
            async (_, db) =>
            {
                var account = await db.Set<Account>().SingleAsync(a => a.Id == person.Id, Ct);
                var (row, _) = AccountToken.Create(account, TokenPurpose.PasswordReset, issuedAt);
                change(row);
                db.Add(row);
                id = row.Id;
            },
            Ct
        );
        return id;
    }

    private static Task<List<Guid>> TokensOfAsync(TestOrganization organization) =>
        organization.ReadAsync(db => db.Set<AccountToken>().Select(t => t.Id).ToListAsync(Ct));
}
