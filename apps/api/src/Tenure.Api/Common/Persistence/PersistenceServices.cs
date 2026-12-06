using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Configuration;

namespace Tenure.Api.Common.Persistence;

public static class PersistenceServices
{
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var connectionString = ConnectionStrings.Tenure(configuration);
        services.AddDbContext<AppDbContext>(options =>
        {
            if (connectionString is null)
            {
                options.UseNpgsql();
            }
            else
            {
                options.UseNpgsql(connectionString);
            }
        });
        return services;
    }
}
