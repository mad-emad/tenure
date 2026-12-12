using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Features.Demo;

/// <summary>
/// <c>POST /api/v1/demo/switch</c> (09-demo.md DEMO-28, 04-security.md SEC-39): replaces this
/// browser's session with one for another of the three demo people of the same organization. The
/// body names the person by key; the user id is read from the organization row, so a switch never
/// leaves the session's own organization. Switching to the current person re-issues the session.
/// </summary>
public static class SwitchDemoPerson
{
    public sealed record Request
    {
        [Required]
        public required DemoPersonKey? Person { get; init; }
    }

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapPost("switch", Handle)
            .WithName(nameof(SwitchDemoPerson))
            .RequireAuthorization(Policies.DemoOrganization)
            .WithMetadata(DemoBudget.Exempt);

    internal static async Task<NoContent> Handle(
        Request request,
        TenantContext tenant,
        DemoSessions sessions,
        CancellationToken ct
    )
    {
        var organizationId = tenant.OrganizationId
            ?? throw new InvalidOperationException("The policy admits only a session.");
        await sessions.EnterAsync(organizationId, request.Person!.Value, ct);
        return TypedResults.NoContent();
    }
}
