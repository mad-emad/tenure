using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Features.Identity.Invitations;

/// <summary>
/// <c>POST /api/v1/invitations/preview</c> (04-security.md SEC-87): the same checks as acceptance,
/// then the person's and the organization's names. It changes nothing.
/// </summary>
public static class PreviewInvitation
{
    public sealed record Request
    {
        [Required, StringLength(64)]
        public required string Token
        {
            get;
            init => field = TextInput.Clean(value);
        }
    }

    public sealed record Response(string DisplayName, string OrganizationName);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("/preview", Handle)
            .WithName(nameof(PreviewInvitation))
            .AllowAnonymous()
            .IgnoreSession()
            .RequireRateLimiting(RateLimits.LinkCompletion);

    internal static async Task<Ok<Response>> Handle(
        Request request,
        TokenCompletion tokens,
        AppDbContext db,
        CancellationToken ct
    )
    {
        var opened = await tokens.OpenAsync(request.Token, TokenPurpose.Invitation, ct);
        var organizationName = await db.Set<Organization.Domain.Organization>()
            .Where(o => o.Id == opened.Token.OrganizationId)
            .Select(o => o.Name)
            .SingleAsync(ct);
        return TypedResults.Ok(new Response(opened.Employee.Name, organizationName));
    }
}
