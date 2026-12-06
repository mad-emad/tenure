using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Persistence;

/// <summary>
/// The Initial migration on a fresh PostgreSQL 18 database of its own (03-data-model.md
/// DM-170, DM-31; 07-testing.md TEST-11), which keeps the one-real-organization index.
/// </summary>
[Trait("Kind", "Integration")]
public sealed class MigrationTests : IAsyncLifetime
{
    private IsolatedDatabase _database = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() =>
        _database = await TestDatabase.CreateIsolatedAsync(Ct);

    public async ValueTask DisposeAsync() => await _database.DisposeAsync();

    [Fact]
    [Trait("Req", "DM-170")]
    public async Task The_migration_applies_to_an_empty_postgresql_18_database()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_database.ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new AppDbContext(options, new TenantContext());
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(Ct);

        await using var version = new NpgsqlCommand("SHOW server_version_num", connection);
        var number = int.Parse(
            (string)(await version.ExecuteScalarAsync(Ct))!,
            System.Globalization.CultureInfo.InvariantCulture
        );
        Assert.Equal(18, number / 10000);
        Assert.Single(db.Database.GetMigrations(), m =>
            m.EndsWith("_Initial", StringComparison.Ordinal)
        );
        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Ct));

        var missing = new List<string>();
        foreach (
            var table in SchemaModel
                .Tables.Select(e => e.GetTableName()!)
                .Distinct(StringComparer.Ordinal)
        )
        {
            await using var exists = new NpgsqlCommand(
                "SELECT to_regclass(@name) IS NOT NULL",
                connection
            );
            exists.Parameters.AddWithValue("name", $"public.{table}");
            if (!(bool)(await exists.ExecuteScalarAsync(Ct))!)
            {
                missing.Add(table);
            }
        }

        Assert.Empty(missing);
    }

    [Fact]
    [Trait("Req", "DM-31")]
    public async Task A_second_real_organization_is_refused()
    {
        await using var api = new ApiFactory(_database.ConnectionString);
        var organization = await TestOrganization.CreateAsync(api, Ct);
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var transaction = await connection.BeginTransactionAsync(Ct);
        await using var copy = new NpgsqlCommand(
            "CREATE TEMP TABLE twin AS SELECT * FROM organizations WHERE id = @id;"
                + "UPDATE twin SET id = gen_random_uuid();"
                + "INSERT INTO organizations SELECT * FROM twin;",
            connection,
            transaction
        );
        copy.Parameters.AddWithValue("id", organization.Id);

        var refused = await Assert.ThrowsAsync<PostgresException>(() =>
            copy.ExecuteNonQueryAsync(Ct)
        );

        Assert.Equal(PostgresErrorCodes.UniqueViolation, refused.SqlState);
        Assert.Equal(ConstraintTests.OneRealOrganization, refused.ConstraintName);
    }
}
