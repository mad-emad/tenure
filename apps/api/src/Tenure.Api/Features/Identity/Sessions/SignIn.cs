using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;
using OrganizationRow = Tenure.Api.Features.Organization.Domain.Organization;

namespace Tenure.Api.Features.Identity.Sessions;

/// <summary><c>POST /api/v1/session</c> (04-security.md SEC-01 to SEC-05).</summary>
public static class SignIn
{
    public sealed record Request
    {
        [Required, StringLength(PasswordRules.EmailMaxLength)]
        public required string Email
        {
            get;
            init => field = TextInput.Clean(value);
        }

        [Required, StringLength(PasswordRules.PasswordMaxLength)]
        public required string Password { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("", Handle)
            .WithName(nameof(SignIn))
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.SignIn);

    internal static async Task<NoContent> Handle(
        Request request,
        AccountLookup lookup,
        AppDbContext db,
        TenantContext tenant,
        CurrentUser user,
        IPasswordHasher<Account> hasher,
        SessionIssuer sessions,
        IActivityLog activity,
        TimeProvider clock,
        CancellationToken ct
    )
    {
        var owner = await lookup.FindForSignInAsync(request.Email, ct);
        if (owner is null)
        {
            throw Refuse(hasher, request.Password);
        }

        tenant.Enter(owner.OrganizationId);
        var found = await (
            from account in db.Set<Account>()
            join employee in db.Set<Employee>() on account.Id equals employee.Id
            join organization in db.Set<OrganizationRow>()
                on account.OrganizationId equals organization.Id
            where account.Id == owner.AccountId
            select new
            {
                account,
                employee,
                organization.TimeZone,
            }
        ).SingleAsync(ct);
        var signingIn = found.account;
        user.ActAs(signingIn.Id, found.employee.Name);

        var now = clock.GetUtcNow();
        if (signingIn.PasswordHash is null)
        {
            throw Refuse(hasher, request.Password);
        }

        // A locked-out account still costs one verification, so its timing matches the others.
        var verified = hasher.VerifyHashedPassword(
            signingIn,
            signingIn.PasswordHash,
            request.Password
        );
        if (signingIn.IsLockedOut(now))
        {
            throw new DomainException(IdentityErrors.InvalidCredentials);
        }

        if (verified == PasswordVerificationResult.Failed)
        {
            signingIn.RecordFailedSignIn(now);
            await db.SaveChangesAsync(ct);
            throw new DomainException(IdentityErrors.InvalidCredentials);
        }

        EnsureMaySignIn(signingIn, found.employee.EndDate, OrgClock.LocalDate(now, found.TimeZone));

        signingIn.RecordSuccessfulSignIn();
        db.Add(new SignInEvent(signingIn.Id, now));
        activity.Record(ActivityAction.SignedIn, found.employee);
        await db.SaveChangesAsync(ct);
        await sessions.SignInAsync(signingIn, demoExpiresAt: null);
        return TypedResults.NoContent();
    }

    // SEC-04: told only to someone who knows the password.
    private static void EnsureMaySignIn(Account account, DateOnly? endDate, DateOnly today)
    {
        if (account.AccessSuspendedAt is not null)
        {
            throw new DomainException(IdentityErrors.AccessSuspended);
        }

        if (endDate is { } end && end < today)
        {
            throw new DomainException(IdentityErrors.EmploymentEnded);
        }

        if (account.ActivatedAt is null)
        {
            throw new DomainException(IdentityErrors.InvalidCredentials);
        }
    }

    // SEC-03: an unknown email or a missing password still runs one hash verification.
    private static DomainException Refuse(IPasswordHasher<Account> hasher, string password)
    {
        DummyAccount.Verify(hasher, password);
        return new DomainException(IdentityErrors.InvalidCredentials);
    }
}
