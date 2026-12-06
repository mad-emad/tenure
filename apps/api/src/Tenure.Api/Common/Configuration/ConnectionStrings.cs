namespace Tenure.Api.Common.Configuration;

public static class ConnectionStrings
{
    /// <summary>The database connection, <c>ConnectionStrings:Tenure</c> (05-architecture.md API-47).</summary>
    public static string? Tenure(IConfiguration configuration) =>
        configuration.GetConnectionString("Tenure");
}
