using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Tenancy;

namespace Tenure.Api.Common.Hosting;

/// <summary>
/// Adds the organization id and user id to each request's log scope once known
/// (05-architecture.md API-49); the trace id comes from activity tracking.
/// </summary>
public static class RequestLogScope
{
    public static IApplicationBuilder UseRequestLogScope(this IApplicationBuilder app) =>
        app.Use(
            async (context, next) =>
            {
                var tenant = context.RequestServices.GetRequiredService<TenantContext>();
                var user = context.RequestServices.GetRequiredService<CurrentUser>();
                if (tenant.OrganizationId is null)
                {
                    await next(context);
                    return;
                }

                var logger = context
                    .RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Tenure.Request");
                using (
                    logger.BeginScope(
                        new Dictionary<string, object?>(StringComparer.Ordinal)
                        {
                            ["OrganizationId"] = tenant.OrganizationId,
                            ["UserId"] = user.IsSignedIn ? user.EmployeeId : null,
                        }
                    )
                )
                {
                    await next(context);
                }
            }
        );
}
