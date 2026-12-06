using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Testcontainers.PostgreSql;

namespace Tenure.Api.Tests.Support;

/// <summary>
/// The test server and the database of the current schema (07-testing.md TEST-10, TEST-11). The
/// server is chosen once: <c>TENURE_TEST_DB</c>, then the <c>test-db</c> service on port 5433,
/// then a reusable container; there is no substitute database.
/// </summary>
public static class TestDatabase
{
    public const string ServerVariable = "TENURE_TEST_DB";
    private const string Image = "postgres:18.7-alpine3.24";
    private const string DefaultServer =
        "Host=127.0.0.1;Port=5433;Username=postgres;Database=postgres;Timeout=3";

    // Serialises database creation across worktrees that share the server (any fixed number).
    private const long CreateLockKey = 0x54_65_6E_75_72_65_02;

    private static readonly Lazy<Task<string>> Server = new(FindServerAsync);
    private static readonly Lazy<Task<string>> Shared = new(CreateSharedAsync);

    /// <summary>First 12 hex characters of SHA-256 over each migration file's path and content (TEST-11).</summary>
    public static string SchemaHash { get; } = ComputeSchemaHash();

    /// <summary>The run's shared database, without the one-real-organization index (TEST-11).</summary>
    public static Task<string> SharedAsync() => Shared.Value;

    /// <summary>A fresh database of the current schema, index in place, for SetupTests and the like.</summary>
    public static async Task<IsolatedDatabase> CreateIsolatedAsync(CancellationToken ct)
    {
        var name = $"tenure_test_{SchemaHash}_{Guid.NewGuid():N}";
        var server = await Server.Value;
        await ExecuteAsync(server, $"CREATE DATABASE \"{name}\"", ct);
        var connection = WithDatabase(server, name);
        await MigrateAsync(connection, ct);
        return new IsolatedDatabase(server, name, connection);
    }

    internal static string ComputeSchemaHash()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var folder = RepositoryPaths.Migrations;
        var files = Directory.Exists(folder)
            ? Directory
                .EnumerateFiles(folder, "*", SearchOption.AllDirectories)
                .Select(path => Path.GetRelativePath(folder, path).Replace('\\', '/'))
                .Order(StringComparer.Ordinal)
            : Enumerable.Empty<string>();
        foreach (var relative in files)
        {
            hash.AppendData(Encoding.UTF8.GetBytes(relative));
            hash.AppendData(File.ReadAllBytes(Path.Combine(folder, relative)));
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset())[..12];
    }

    internal static Task ExecuteAsync(string connection, string sql, CancellationToken ct) =>
        ExecuteAsync(connection, sql, null, ct);

    private static async Task ExecuteAsync(
        string connection,
        string sql,
        NpgsqlConnection? open,
        CancellationToken ct
    )
    {
        if (open is not null)
        {
            await using var onOpen = new NpgsqlCommand(sql, open);
            await onOpen.ExecuteNonQueryAsync(ct);
            return;
        }

        await using var database = new NpgsqlConnection(connection);
        await database.OpenAsync(ct);
        await using var command = new NpgsqlCommand(sql, database);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task<string> CreateSharedAsync()
    {
        var server = await Server.Value;
        var name = $"tenure_test_{SchemaHash}";
        await using var admin = new NpgsqlConnection(server);
        await admin.OpenAsync(CancellationToken.None);
        await ExecuteAsync(server, $"SELECT pg_advisory_lock({CreateLockKey})", admin, default);
        try
        {
            await using var exists = new NpgsqlCommand(
                "SELECT 1 FROM pg_database WHERE datname = @name",
                admin
            );
            exists.Parameters.AddWithValue("name", name);
            if (await exists.ExecuteScalarAsync(CancellationToken.None) is null)
            {
                await ExecuteAsync(server, $"CREATE DATABASE \"{name}\"", admin, default);
                var created = WithDatabase(server, name);
                await MigrateAsync(created, default);
                // Every test makes its own real organization, so the shared database cannot keep
                // the one-real-organization index of DM-31 (TEST-11).
                await ExecuteAsync(
                    created,
                    "DROP INDEX IF EXISTS ux_organizations_is_demo",
                    default
                );
            }
        }
        finally
        {
            await ExecuteAsync(
                server,
                $"SELECT pg_advisory_unlock({CreateLockKey})",
                admin,
                default
            );
        }

        return WithDatabase(server, name);
    }

    private static async Task MigrateAsync(string connection, CancellationToken ct)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using var db = new AppDbContext(options, new TenantContext());
        await db.Database.MigrateAsync(ct);
    }

    private static async Task<string> FindServerAsync()
    {
        var environment = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        if (environment[ServerVariable] is { Length: > 0 } configured)
        {
            return await AnswersAsync(configured)
                ? configured
                : throw Unavailable($"{ServerVariable} is set but its server does not answer.");
        }

        if (await AnswersAsync(DefaultServer))
        {
            return DefaultServer;
        }

        try
        {
            var container = new PostgreSqlBuilder(Image)
                .WithReuse(true)
                .WithTmpfsMount("/var/lib/postgresql")
                .WithCommand("-c", "fsync=off", "-c", "synchronous_commit=off")
                .WithCommand("-c", "full_page_writes=off")
                .Build();
            await container.StartAsync(CancellationToken.None);
            return container.GetConnectionString();
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            throw Unavailable($"Starting a container failed: {exception.Message}");
        }
    }

    private static async Task<bool> AnswersAsync(string connection)
    {
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync(CancellationToken.None);
            return true;
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            return false;
        }
    }

    private static InvalidOperationException Unavailable(string reason) =>
        new(
            $"No test database server. {reason} Set {ServerVariable}, start the test-db service "
                + "(pnpm dev), or make Docker available for Testcontainers (07-testing.md TEST-10)."
        );

    private static string WithDatabase(string server, string database) =>
        new NpgsqlConnectionStringBuilder(server) { Database = database }.ConnectionString;
}

/// <summary>A database of its own for one test class, dropped when the class ends (TEST-11).</summary>
public sealed class IsolatedDatabase(string server, string name, string connectionString)
    : IAsyncDisposable
{
    public string ConnectionString { get; } = connectionString;

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await TestDatabase.ExecuteAsync(server, $"DROP DATABASE \"{name}\" WITH (FORCE)", default);
    }
}
