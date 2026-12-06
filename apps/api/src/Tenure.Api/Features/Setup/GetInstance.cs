using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.Setup;

/// <summary>Public facts about this installation (05-architecture.md API-76, 08-self-hosting.md HOST-50).</summary>
public static class GetInstance
{
    public sealed record Response(bool SetupRequired, bool DemoEnabled, int DemoLifetimeHours);

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", Handle).WithName(nameof(GetInstance)).AllowAnonymous();

    // Until the platform package adds organizations and the demo options, no organization can
    // exist (setup is required) and the demo is off with its default lifetime.
    internal static Ok<Response> Handle() =>
        TypedResults.Ok(
            new Response(SetupRequired: true, DemoEnabled: false, DemoLifetimeHours: 4)
        );
}

/// <summary>
/// The Setup module's route group. It sits in this file because the foundation package owns only
/// GetInstance.cs of Features/Setup; the platform package moves it to SetupEndpoints.cs.
/// </summary>
public sealed class SetupEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var instance = app.MapApiGroup("instance", tag: "setup");
        GetInstance.Map(instance);
    }
}
