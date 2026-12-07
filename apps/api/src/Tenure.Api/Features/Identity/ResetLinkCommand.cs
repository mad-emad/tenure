using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity;

/// <summary>
/// <c>reset-link --email &lt;address&gt;</c> (08-self-hosting.md HOST-59, 04-security.md SEC-35):
/// prints a one-time password-reset link for the active user with that email and writes an audit
/// event with the system as actor. Exit 2 when no active user has that email or the user belongs
/// to a demo organization.
/// </summary>
public sealed class ResetLinkCommand : IConsoleCommand
{
    public const int Refused = 2;

    public string Name => "reset-link";

    public async Task<int> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken
    )
    {
        if (
            arguments.Count != 2
            || !string.Equals(arguments[0], "--email", StringComparison.Ordinal)
        )
        {
            ConsoleOutput.Error("Usage: reset-link --email <address>");
            return Refused;
        }

        await using var host = CommandHost.Create();
        await using var scope = host.CreateAsyncScope();
        return await IssueAsync(scope.ServiceProvider, arguments[1], cancellationToken);
    }

    /// <summary>The command's work, in a scope the caller provides (the test host calls this directly).</summary>
    public static async Task<int> IssueAsync(
        IServiceProvider services,
        string email,
        CancellationToken ct
    )
    {
        var owners = await services
            .GetRequiredService<AccountLookup>()
            .FindAllByEmailAsync(email, ct);
        var owner = owners.FirstOrDefault(o => !o.IsDemo);
        if (owner is null)
        {
            ConsoleOutput.Error(
                owners.Count > 0
                    ? "That email belongs to a demo organization; demo people have no password."
                    : "No active user has that email."
            );
            return Refused;
        }

        // The recovery command enters the organization its lookup found (ISO-05).
        services.GetRequiredService<TenantContext>().Enter(owner.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        var clock = services.GetRequiredService<OrgClock>();
        var found = await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where account.Id == owner.AccountId
            select new { account, employee }
        ).SingleAsync(ct);
        if (
            found.account.PasswordHash is null
            || !found.account.MaySignIn(found.employee, clock.Today)
        )
        {
            ConsoleOutput.Error("No active user has that email.");
            return Refused;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var issued = await AccountTokens.IssueAsync(
            db,
            found.account,
            TokenPurpose.PasswordReset,
            clock.Now,
            ct
        );
        services
            .GetRequiredService<IActivityLog>()
            .Record(
                ActivityAction.PasswordResetLinkIssued,
                found.employee,
                "Password reset link issued from the server console"
            );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var publicUrl = services.GetRequiredService<IOptions<TenureOptions>>().Value.PublicUri;
        ConsoleOutput.Line(AccountTokens.Link(publicUrl, TokenPurpose.PasswordReset, issued.Token));
        return 0;
    }
}
