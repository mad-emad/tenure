using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity.Passwords;

/// <summary>
/// <c>PUT /api/v1/me/password</c> (04-security.md SEC-18): the current password must verify (a
/// wrong one counts toward lockout); the new one ends the person's other sessions and this
/// session gets a fresh cookie (SEC-12).
/// </summary>
public static class ChangeOwnPassword
{
    public sealed record Request
    {
        [Required, StringLength(PasswordRules.PasswordMaxLength)]
        public required string CurrentPassword { get; init; }

        [
            Required,
            StringLength(
                PasswordRules.PasswordMaxLength,
                MinimumLength = PasswordRules.PasswordMinLength
            )
        ]
        public required string NewPassword { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPut("", Handle)
            .WithName(nameof(ChangeOwnPassword))
            .RequireAuthorization(Policies.SignedIn);

    internal static async Task<NoContent> Handle(
        Request request,
        CurrentUser user,
        AppDbContext db,
        IPasswordHasher<Account> hasher,
        IActivityLog activity,
        SessionIssuer sessions,
        TimeProvider clock,
        CancellationToken ct
    )
    {
        if (user.IsDemoOrganization)
        {
            throw DemoRestrictions.FeatureDisabled();
        }

        var account = await db.RequireAsync<Account>(user.EmployeeId, ct);
        var now = clock.GetUtcNow();
        var verified =
            account.PasswordHash is not null
            && !account.IsLockedOut(now)
            && hasher.VerifyHashedPassword(account, account.PasswordHash, request.CurrentPassword)
                != PasswordVerificationResult.Failed;
        if (!verified)
        {
            account.RecordFailedSignIn(now);
            await db.SaveChangesAsync(ct);
            throw new InvalidRequestException(
                "currentPassword",
                "The current password is incorrect."
            );
        }

        if (!PasswordRules.IsPasswordAllowed(request.NewPassword, account.Email))
        {
            throw new InvalidRequestException(
                "newPassword",
                "The password cannot be your email address."
            );
        }

        account.SetPasswordHash(hasher.HashPassword(account, request.NewPassword));
        activity.Record(
            ActivityAction.PasswordChanged,
            await db.RequireAsync<Employee>(account.Id, ct)
        );
        await db.SaveChangesAsync(ct);
        await sessions.SignInAsync(account, demoExpiresAt: null);
        return TypedResults.NoContent();
    }
}
