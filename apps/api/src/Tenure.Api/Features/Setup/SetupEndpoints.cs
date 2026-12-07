using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Hosting;

namespace Tenure.Api.Features.Setup;

/// <summary>The Setup module's services and route groups (05-architecture.md §2.2).</summary>
public sealed class SetupEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<SetupCode>();
        services.AddScoped<SetupAvailability>();
        services.AddScoped<IOrganizationFactory, OrganizationFactory>();
        if (!BuildContext.IsGeneratingDocument)
        {
            services.AddHostedService<SetupAnnouncement>();
        }
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var instance = app.MapApiGroup("instance", tag: "setup");
        GetInstance.Map(instance);

        // Setup exists only while it is open; otherwise every request answers 404, whatever its
        // body (SEC-31).
        var setup = app.MapApiGroup("setup", tag: "setup")
            .OnlyWhen(context =>
                context
                    .RequestServices.GetRequiredService<SetupAvailability>()
                    .IsOpenAsync(context.RequestAborted)
            );
        CheckSetupCode.Map(setup);
        CompleteSetup.Map(setup);
    }
}
