using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Email;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Errors;
using Tenure.Api.Common.Health;
using Tenure.Api.Common.Jobs;
using Tenure.Api.Common.OpenApi;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.RateLimiting;

namespace Tenure.Api.Common.Hosting;

/// <summary>The platform registration and pipeline that <c>Program.cs</c> calls (05-architecture.md API-02).</summary>
public static class Platform
{
    public static WebApplicationBuilder AddPlatformServices(this WebApplicationBuilder builder)
    {
        // An empty Compose variable leaves the option's default (CFG-03, API-46).
        NonEmptyEnvironmentVariables.ReplaceIn(builder.Configuration);
        ConfigureLogging(builder);

        builder.WebHost.ConfigureKestrel(options =>
        {
            // 1 MB unless the endpoint raises it (SEC-44, RequestBodyLimits).
            options.Limits.MaxRequestBodySize = RequestBodyLimits.DefaultBytes;
            options.AddServerHeader = false;
        });

        AddServices(builder.Services, builder.Configuration);
        return builder;
    }

    private static void ConfigureLogging(WebApplicationBuilder builder)
    {
        builder.Logging.ClearProviders();
        builder.Logging.Configure(options =>
            options.ActivityTrackingOptions =
                ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId
        );
        if (builder.Environment.IsDevelopment())
        {
            builder.Logging.AddSimpleConsole(options =>
            {
                options.UseUtcTimestamp = true;
                options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
                options.IncludeScopes = true;
            });
        }
        else
        {
            builder.Logging.AddJsonConsole(options =>
            {
                options.UseUtcTimestamp = true;
                // A JSON value: no separator space, unlike the console format above (HOST-85).
                options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
                options.IncludeScopes = true;
            });
        }
    }

    private static void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        var generating = BuildContext.IsGeneratingDocument;
        services.AddSingleton(TimeProvider.System);
        services.AddTenureOptions(validateOnStart: !generating);
        // Hosted services start in registration order, so the checks of HOST-12, HOST-65 and
        // HOST-43 are registered before every service, ours or the framework's, that may touch
        // the database at start (StartupTests pins this).
        if (!generating)
        {
            services.AddHostedService<StartupChecks>();
        }

        // Numbers are JSON numbers, enums camelCase strings, unknown members refused (API-60, API-61).
        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.SerializerOptions.Converters.Add(
                new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)
            );
            options.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
        });
        // Binding failures reach the one exception handler, which gives them their codes (§3.5).
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        services.Configure<FormOptions>(options =>
            options.MultipartBodyLengthLimit = RequestBodyLimits.UploadBytes
        );
        services.AddValidation();
        services.AddTenureProblemDetails();
        services.AddOpenApi("v1", OpenApiConventions.Configure);

        services.AddPersistence(configuration);
        services.AddPlatformCoreServices();
        services.AddTenureAuth();
        services.AddTenureRateLimits();
        services.AddHealth();

        services.AddSingleton<DailyTaskHost>();
        if (!generating)
        {
            services.AddHostedService<EmailOutboxService>();
            services.AddHostedService(provider => provider.GetRequiredService<DailyTaskHost>());
        }
    }

    public static WebApplication UsePlatformPipeline(this WebApplication app)
    {
        // First, so every request is logged once with its final status (HOST-86).
        app.UseRequestLog();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseSecurityHeaders();
        app.UseRouting();
        app.UseSameOrigin();
        app.UseRequestBodyLimits();
        app.UseAuthentication();
        app.UseRequestLogScope();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.UseEndpointGates();
        app.UseQueryEnums();

        app.MapHealth();
        if (app.Services.GetRequiredService<IOptions<ApiReferenceOptions>>().Value.Enabled)
        {
            MapApiReference(app);
        }

        return app;
    }

    // The document and the reference, only while enabled (API-70, SEC-65). The reference page
    // ships its assets with the API and has its own CSP that allows exactly those.
    private static void MapApiReference(WebApplication app)
    {
        app.MapOpenApi($"{ApiGroupExtensions.BasePath}/openapi.json")
            .AllowAnonymous()
            .ExcludeFromDescription();
        app.MapScalarApiReference($"{ApiGroupExtensions.BasePath}/reference", options =>
                options.WithOpenApiRoutePattern($"{ApiGroupExtensions.BasePath}/openapi.json")
            )
            .AllowAnonymous()
            .ExcludeFromDescription()
            .AddEndpointFilter(
                (context, next) =>
                {
                    context.HttpContext.Response.Headers.ContentSecurityPolicy =
                        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self'; frame-ancestors 'none'";
                    return next(context);
                }
            );
    }
}
