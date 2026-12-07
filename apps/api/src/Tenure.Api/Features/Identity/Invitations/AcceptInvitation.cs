using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Identity.Invitations;

/// <summary>
/// <c>POST /api/v1/invitations/accept</c> (04-security.md SEC-24): sets the password and moves the
/// account from Invited to Active; it does not sign the person in.
/// </summary>
public static class AcceptInvitation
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
        public required string Password { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/accept", Handle)
            .WithName(nameof(AcceptInvitation))
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.LinkCompletion);

    internal static async Task<NoContent> Handle(
        Request request,
        TokenCompletion tokens,
        AppDbContext db,
        IActivityLog activity,
        OrgClock clock,
        CancellationToken ct
    )
    {
        await using var transaction = await tokens.BeginAsync(ct);
        var opened = await tokens.OpenAsync(request.Token, TokenPurpose.Invitation, ct);
        tokens.SetPassword(opened, request.Password, "password");
        opened.Account.Activate(clock.Now);
        activity.Record(ActivityAction.InvitationAccepted, opened.Employee);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
