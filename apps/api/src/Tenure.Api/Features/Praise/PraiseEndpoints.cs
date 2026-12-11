using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;

namespace Tenure.Api.Features.Praise;

/// <summary>Registers Praise endpoints and demo seed (05-architecture.md API-10).</summary>
public sealed class PraiseEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services) =>
        services.AddScoped<IDemoSeed, PraiseDemoSeed>();

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapApiGroup("praise", tag: "praise");
        ListPraise.Map(group);
        GetPraise.Map(group);
        GivePraise.Map(group);
        DeletePraise.Map(group);
    }
}
