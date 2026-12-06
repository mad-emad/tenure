using System.Text.Json.Serialization;
using Microsoft.OpenApi;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Health;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Hosting;

/// <summary>The platform registration and pipeline that <c>Program.cs</c> calls (05-architecture.md API-02).</summary>
public static class Platform
{
    public static WebApplicationBuilder AddPlatformServices(this WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        if (builder.Environment.IsDevelopment())
        {
            builder.Logging.AddSimpleConsole(options => options.UseUtcTimestamp = true);
        }
        else
        {
            builder.Logging.AddJsonConsole(options => options.UseUtcTimestamp = true);
        }

        // Numbers are JSON numbers on the wire, never strings (05-architecture.md API-60).
        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict
        );
        builder.Services.AddOpenApi("v1", options =>
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1
        );
        builder.Services.AddPersistence(builder.Configuration);
        builder.Services.AddHealth();
        builder.Services.AddEndpointGroupServices();
        return builder;
    }

    public static WebApplication UsePlatformPipeline(this WebApplication app)
    {
        app.MapHealth();
        return app;
    }
}
