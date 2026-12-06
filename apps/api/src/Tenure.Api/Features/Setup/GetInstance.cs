using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Configuration;

namespace Tenure.Api.Features.Setup;

/// <summary>Public facts about this installation (05-architecture.md API-76, 08-self-hosting.md HOST-50).</summary>
public static class GetInstance
{
    /// <summary>Exactly three facts, because the endpoint is public (04-security.md SEC-34).</summary>
    public sealed record Response(bool SetupRequired, bool DemoEnabled, int DemoLifetimeHours);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle).WithName(nameof(GetInstance)).AllowAnonymous().IgnoreSession();

    internal static async Task<Ok<Response>> Handle(
        SetupAvailability setup,
        IOptions<DemoOptions> demo,
        CancellationToken ct
    ) =>
        TypedResults.Ok(
            new Response(
                SetupRequired: await setup.IsOpenAsync(ct),
                DemoEnabled: demo.Value.Enabled,
                DemoLifetimeHours: demo.Value.LifetimeHours
            )
        );
}
