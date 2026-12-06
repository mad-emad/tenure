namespace Tenure.Api.Common.Endpoints;

public static class EndpointDiscovery
{
    private static readonly IEndpointGroup[] Groups =
    [
        .. typeof(EndpointDiscovery)
            .Assembly.GetTypes()
            .Where(type =>
                type is { IsClass: true, IsAbstract: false }
                && typeof(IEndpointGroup).IsAssignableFrom(type)
            )
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .Select(type => (IEndpointGroup)Activator.CreateInstance(type)!), // public parameterless constructor
    ];

    public static IServiceCollection AddEndpointGroupServices(this IServiceCollection services)
    {
        foreach (var group in Groups)
        {
            group.AddServices(services);
        }

        return services;
    }

    public static IEndpointRouteBuilder MapEndpointGroups(this IEndpointRouteBuilder app)
    {
        foreach (var group in Groups)
        {
            group.Map(app);
        }

        return app;
    }
}
