using Npgsql;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Persistence;

/// <summary>
/// Deleting one organization row deletes everything it owns, in one statement
/// (03-data-model.md DM-8, DM-10).
/// </summary>
[Trait("Kind", "Integration")]
public sealed class CascadeTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    [Trait("Req", "DM-8")]
    public async Task Deleting_an_organization_with_a_row_in_every_table_removes_every_row()
    {
        var graph = await FullOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var id = graph.Organization.Id;
        await using var connection = new NpgsqlConnection(await TestDatabase.SharedAsync());
        await connection.OpenAsync(Ct);
        var tables = SchemaModel.OrganizationOwnedTables;

        var empty = await TablesWithoutRowsAsync(connection, tables, id);
        await using (
            var delete = new NpgsqlCommand("DELETE FROM organizations WHERE id = @id", connection)
        )
        {
            delete.Parameters.AddWithValue("id", id);
            Assert.Equal(1, await delete.ExecuteNonQueryAsync(Ct));
        }

        var left = new List<string>();
        foreach (var table in tables)
        {
            var count = await SchemaModel.CountAsync(
                connection,
                $"SELECT count(*) FROM {table} WHERE organization_id = @id",
                id,
                Ct
            );
            if (count > 0)
            {
                left.Add($"{table}: {count}");
            }
        }

        Assert.Empty(empty);
        Assert.Empty(left);
        Assert.Equal(
            0,
            await SchemaModel.CountAsync(
                connection,
                "SELECT count(*) FROM organizations WHERE id = @id",
                id,
                Ct
            )
        );
    }

    private static async Task<List<string>> TablesWithoutRowsAsync(
        NpgsqlConnection connection,
        IEnumerable<string> tables,
        Guid id
    )
    {
        var empty = new List<string>();
        foreach (var table in tables)
        {
            var sql = $"SELECT count(*) FROM {table} WHERE organization_id = @id";
            if (await SchemaModel.CountAsync(connection, sql, id, Ct) == 0)
            {
                empty.Add(table);
            }
        }

        return empty;
    }
}
