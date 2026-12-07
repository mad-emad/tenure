using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Email;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity.PasswordResets;

/// <summary>
/// <c>POST /api/v1/password-resets</c> (04-security.md SEC-23): always 202 with an empty body. The
/// lookup, the token and the email happen later in the email outbox, so the response time does
/// not depend on whether the account exists.
/// </summary>
public static class RequestPasswordReset
{
    /// <summary>At most 3 reset emails per user per hour; further requests are dropped silently.</summary>
    public const int MaxPerHour = 3;

    public sealed record Request
    {
        [Required, StringLength(PasswordRules.EmailMaxLength)]
        public required string Email
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(RequestPasswordReset))
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.ResetRequest);

    internal static Accepted Handle(
        Request request,
        EmailOutbox outbox,
        IOptions<EmailOptions> email
    )
    {
        // Without SMTP nothing is issued (SEC-23); the page shows the fixed text of HOST-75.
        if (email.Value.IsEnabled)
        {
            var address = request.Email;
            outbox.Enqueue((services, ct) => SendAsync(services, address, ct));
        }

        return TypedResults.Accepted((string?)null);
    }

    /// <summary>The queued consumer: the allow-listed lookup, then everything inside that organization.</summary>
    internal static async Task SendAsync(
        IServiceProvider services,
        string email,
        CancellationToken ct
    )
    {
        var owner = await services
            .GetRequiredService<AccountLookup>()
            .FindForSignInAsync(email, ct);
        if (owner is null)
        {
            return;
        }

        services.GetRequiredService<TenantContext>().Enter(owner.OrganizationId);
        var db = services.GetRequiredService<AppDbContext>();
        var clock = services.GetRequiredService<OrgClock>();
        var now = clock.Now;
        var found = await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            where account.Id == owner.AccountId
            select new { account, employee }
        ).SingleAsync(ct);
        var (target, person) = (found.account, found.employee);
        if (target.PasswordHash is null || !target.MaySignIn(person, clock.Today))
        {
            return;
        }

        var hourAgo = now.AddHours(-1);
        var recent = await db.Set<AccountToken>()
            .CountAsync(
                t =>
                    t.AccountId == target.Id
                    && t.Purpose == TokenPurpose.PasswordReset
                    && t.CreatedAt > hourAgo,
                ct
            );
        if (recent >= MaxPerHour)
        {
            return;
        }

        services.GetRequiredService<CurrentUser>().ActAs(person.Id, person.Name);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var issued = await AccountTokens.IssueAsync(
            db,
            target,
            TokenPurpose.PasswordReset,
            now,
            ct
        );
        services
            .GetRequiredService<IActivityLog>()
            .Record(ActivityAction.PasswordResetLinkIssued, person);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        var publicUrl = services.GetRequiredService<IOptions<TenureOptions>>().Value.PublicUri;
        var link = AccountTokens.Link(publicUrl, TokenPurpose.PasswordReset, issued.Token);
        await services
            .GetRequiredService<IEmailSender>()
            .TrySendAsync(EmailTemplates.PasswordReset(target.Email!, person.Name, link), ct);
    }
}
