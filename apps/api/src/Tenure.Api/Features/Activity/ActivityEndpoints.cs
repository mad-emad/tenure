using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.Activity;

/// <summary>Registers Activity and Sign-in Activity endpoints and demo seed (05-architecture.md API-10).</summary>
public sealed class ActivityEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services) =>
        services.AddScoped<IDemoSeed, ActivityDemoSeed>();

    public void Map(IEndpointRouteBuilder app)
    {
        var activity = app.MapApiGroup("activity", tag: "activity");
        ListActivity.Map(activity);
        ListActivityFilters.Map(activity);

        var signIns = app.MapApiGroup("sign-in-activity", tag: "activity");
        GetSignInActivity.Map(signIns);
    }
}
