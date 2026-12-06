using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Configuration;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Common.Persistence;

public static class PersistenceServices
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString = ConnectionStrings.Tenure(configuration);
        services.AddScoped<TenantContext>();
        services.AddScoped<TenantSaveChangesInterceptor>();
        services.AddScoped<AuditInterceptor>();
        services.AddDbContext<AppDbContext>(
            (provider, options) =>
            {
                if (connectionString is null)
                {
                    options.UseNpgsql();
                }
                else
                {
                    options.UseNpgsql(connectionString);
                }

                options
                    .UseSnakeCaseNamingConvention()
                    .AddInterceptors(
                        provider.GetRequiredService<TenantSaveChangesInterceptor>(),
                        provider.GetRequiredService<AuditInterceptor>()
                    );
            }
        );
        return services;
    }
}
