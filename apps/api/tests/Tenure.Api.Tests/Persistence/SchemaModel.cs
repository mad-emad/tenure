using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Tests.Persistence;

/// <summary>The design-time model of the API and small SQL helpers for the schema tests.</summary>
internal static class SchemaModel
{
    private static readonly Lazy<IModel> Instance = new(Build);

    public static IModel Model => Instance.Value;

    public static IEnumerable<IEntityType> Tables =>
        Model.GetEntityTypes().Where(e => !e.IsOwned() && e.GetTableName() is not null);

    /// <summary>Every table with an <c>organization_id</c> column, sorted.</summary>
    public static IReadOnlyList<string> OrganizationOwnedTables =>
        Tables
            .Where(e => e.FindProperty("OrganizationId") is not null)
            .Select(e => e.GetTableName()!)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

    public static async Task<long> CountAsync(
        NpgsqlConnection connection,
        string sql,
        Guid id,
        CancellationToken ct
    )
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("id", id);
        return Convert.ToInt64(
            await command.ExecuteScalarAsync(ct),
            System.Globalization.CultureInfo.InvariantCulture
        );
    }

    private static IModel Build()
    {
        using var services = CommandHost.Create();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return db.GetService<IDesignTimeModel>().Model;
    }
}
