using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Tenure.Api.Common.Hosting;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// <c>migrate</c>: applies every pending migration through <c>ConnectionStrings:Tenure</c>, then
/// revokes the application role's right to change the audit trail (08-self-hosting.md HOST-41,
/// HOST-47). It never seeds data.
/// </summary>
public sealed class MigrateCommand : IConsoleCommand
{
    private const string RevokeAuditChanges = """
        DO $$ BEGIN IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'tenure_app') THEN REVOKE UPDATE, DELETE ON audit_events FROM tenure_app; END IF; END $$;
        """;

    public string Name => "migrate";

    public async Task<int> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await using var host = CommandHost.Create();
            await using var scope = host.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            if (pending.Count == 0)
            {
                ConsoleOutput.Line("No pending migrations");
            }
            else
            {
                var migrator = db.GetService<IMigrator>();
                foreach (var migration in pending)
                {
                    await migrator.MigrateAsync(migration, cancellationToken);
                    ConsoleOutput.Line($"Applied migration {migration}");
                }
            }

#pragma warning disable RS0030 // the privilege statement of HOST-47, allow-listed by API-34 and ISO-11; constant SQL
            await db.Database.ExecuteSqlRawAsync(RevokeAuditChanges, cancellationToken);
#pragma warning restore RS0030
            return 0;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            ConsoleOutput.Error(
                $"Migration failed: {exception.GetType().Name}: {exception.Message}"
            );
            return 1;
        }
    }
}
