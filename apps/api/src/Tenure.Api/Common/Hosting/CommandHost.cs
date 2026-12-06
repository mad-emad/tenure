using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Hosting;

/// <summary>
/// The services a console command needs and nothing else (05-architecture.md API-02): the
/// configuration, the database context and the clock, without the web-only option validation,
/// the storage probe or the pending-migration check.
/// </summary>
public static class CommandHost
{
    public static ServiceProvider Create(Action<IServiceCollection>? configure = null)
    {
        var environment = new ConfigurationBuilder()
            .AddEnvironmentVariables(prefix: "ASPNETCORE_")
            .AddEnvironmentVariables(prefix: "DOTNET_")
            .Build();
        var environmentName = environment["ENVIRONMENT"] ?? "Production";

        var builder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
            .AddEnvironmentVariables();
        NonEmptyEnvironmentVariables.ReplaceIn(builder);
        var configuration = builder.Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton(new CommandEnvironment(environmentName));
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddTenureOptions(validateOnStart: false);
        services.AddPersistence(configuration);
        services.AddPlatformCoreServices();
        configure?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }
}
