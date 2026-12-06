namespace Tenure.Api.Common.Endpoints;

/// <summary>
/// A module's route groups. Every non-abstract implementation is found at start-up
/// (05-architecture.md API-05, API-08); there is no list of modules anywhere.
/// </summary>
public interface IEndpointGroup
{
    public void AddServices(IServiceCollection services) { }

    public void Map(IEndpointRouteBuilder app);
}
