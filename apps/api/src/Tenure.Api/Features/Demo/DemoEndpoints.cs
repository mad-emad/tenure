using Microsoft.Extensions.Options;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Hosting;

namespace Tenure.Api.Features.Demo;

/// <summary>The Demo module's services and route group (05-architecture.md §2.2).</summary>
public sealed class DemoEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<DemoScope>();
        services.AddSingleton<DemoStartLimits>();
        services.AddSingleton<DemoBudget>();
        services.AddScoped<DemoSessions>();
        services.AddScoped<DemoProvisioner>();
        DemoWriteLimits.AddTo(services);

        // TEST-19: the tests run the cleanup through the singleton; only the host starts it.
        services.AddSingleton<DemoCleanup>();
        if (!BuildContext.IsGeneratingDocument)
        {
            services.AddHostedService(provider => provider.GetRequiredService<DemoCleanup>());
        }
    }

    public void Map(IEndpointRouteBuilder app)
    {
        // Every demo endpoint exists only while the demo is enabled (DEMO-04).
        var demo = app.MapApiGroup("demo", tag: "demo")
            .OnlyWhen(context =>
                Task.FromResult(
                    context
                        .RequestServices.GetRequiredService<IOptions<DemoOptions>>()
                        .Value.Enabled
                )
            );
        GetDemo.Map(demo);
        StartDemo.Map(demo);
        StartOver.Map(demo);
        SwitchDemoPerson.Map(demo);
        ListDemoSamples.Map(demo);
    }
}
