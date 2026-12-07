using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Identity.PasswordResets;

/// <summary>
/// <c>POST /api/v1/password-resets/complete</c> (04-security.md SEC-24): sets the new password,
/// uses the token, rotates the stamp and clears the lockout; it does not sign the person in.
/// </summary>
public static class CompletePasswordReset
{
    public sealed record Request
    {
        [Required, StringLength(64)]
        public required string Token
        {
            get;
            init => field = TextInput.Clean(value);
        }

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
            .MapPost("/complete", Handle)
            .WithName(nameof(CompletePasswordReset))
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.LinkCompletion);

    internal static async Task<NoContent> Handle(
        Request request,
        TokenCompletion tokens,
        AppDbContext db,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        await using var transaction = await tokens.BeginAsync(ct);
        var opened = await tokens.OpenAsync(request.Token, TokenPurpose.PasswordReset, ct);
        tokens.SetPassword(opened, request.NewPassword, "newPassword");
        activity.Record(ActivityAction.PasswordReset, opened.Employee);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
