using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Tests.Persistence;

/// <summary>
/// The model test of 03-data-model.md DM-172 and the rules it rests on (DM-7, DM-10, DM-11,
/// DM-27): built from the model with no database.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class SchemaModelTests
{
    // PostgreSQL cuts identifiers longer than this, so two long names could collide.
    private const int MaxIdentifierLength = 63;

    private static readonly string[] SoftDeleteColumns = ["is_deleted", "deleted_at", "deleted_by"];

    [Fact]
    [Trait("Req", "DM-172")]
    public void Every_organization_owned_table_cascades_from_its_organization()
    {
        var violations = SchemaModel
            .Tables.Where(e => e.FindProperty("OrganizationId") is not null)
            .Where(e =>
                !e.GetForeignKeys()
                    .Any(fk =>
                        string.Equals(
                            fk.PrincipalEntityType.GetTableName(),
                            "organizations",
                            StringComparison.Ordinal
                        )
                        && fk.Properties is [{ Name: "OrganizationId" }]
                        && fk.DeleteBehavior == DeleteBehavior.Cascade
                    )
            )
            .Select(e => e.GetTableName());

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "DM-172")]
    public void Every_foreign_key_cascades_or_is_refused_while_in_use()
    {
        var violations = SchemaModel
            .Tables.SelectMany(e => e.GetForeignKeys())
            .Where(fk =>
                fk.DeleteBehavior is not (DeleteBehavior.Cascade or DeleteBehavior.NoAction)
            )
            .Select(fk => $"{fk.GetConstraintName()} {fk.DeleteBehavior}");

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "DM-27")]
    public void No_table_has_a_soft_delete_column()
    {
        var violations =
            from entity in SchemaModel.Tables
            let table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema())
            from property in entity.GetProperties()
            let column = property.GetColumnName(table)
            where SoftDeleteColumns.Contains(column, StringComparer.Ordinal)
            select $"{table.Name}.{column}";

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "DM-170")]
    public void Every_identifier_fits_in_postgresql()
    {
        var names = SchemaModel.Tables.SelectMany(Identifiers);

        Assert.DoesNotContain(names, name => name.Length > MaxIdentifierLength);
    }

    [Fact]
    [Trait("Req", "DM-170")]
    public void Every_unique_index_and_check_constraint_has_a_refusal_case()
    {
        var named = ConstraintTests.CaseNames.ToHashSet(StringComparer.Ordinal);
        var model = SchemaModel
            .Tables.SelectMany(e =>
                e.GetIndexes()
                    .Where(i => i.IsUnique)
                    .Select(i => i.GetDatabaseName()!)
                    .Concat(e.GetCheckConstraints().Select(c => c.Name!))
            )
            .ToHashSet(StringComparer.Ordinal);
        var foreignKeys = SchemaModel
            .Tables.SelectMany(e => e.GetForeignKeys())
            .Select(fk => fk.GetConstraintName()!);

        Assert.Empty(
            model
                .Except(named, StringComparer.Ordinal)
                .Except([ConstraintTests.OneRealOrganization], StringComparer.Ordinal)
        );
        Assert.Empty(
            named.Except(model, StringComparer.Ordinal).Except(foreignKeys, StringComparer.Ordinal)
        );
    }

    // EF Core drops its own foreign-key index when a configured index starts with the same column,
    // even a filtered one; a filtered index cannot serve a cascade or an "every status" read. A
    // filter of "<column> IS NOT NULL" can, because every lookup by a value already implies it.
    [Fact]
    [Trait("Req", "DM-13")]
    public void Every_foreign_key_column_leads_an_unfiltered_index()
    {
        var violations =
            from entity in SchemaModel.Tables
            from fk in entity.GetForeignKeys()
            let column = fk.Properties[0]
            where
                !entity
                    .GetIndexes()
                    .Any(i =>
                        i.Properties[0] == column
                        && (
                            i.GetFilter() is null
                            || string.Equals(
                                i.GetFilter(),
                                $"{column.GetColumnName()} IS NOT NULL",
                                StringComparison.Ordinal
                            )
                        )
                    ) && !entity.GetKeys().Any(k => k.Properties[0] == column)
            select $"{entity.GetTableName()}.{column.GetColumnName()}";

        Assert.Empty(violations.Distinct(StringComparer.Ordinal));
    }

    [Fact]
    [Trait("Req", "DM-25")]
    public void Every_unique_name_compares_case_insensitively()
    {
        var violations =
            from entity in SchemaModel.Tables
            from index in entity.GetIndexes()
            where index.IsUnique
            from property in index.Properties.OfType<IProperty>()
            where
                string.Equals(property.Name, "Name", StringComparison.Ordinal)
                && !string.Equals(
                    property.GetCollation(),
                    ModelConventions.CaseInsensitive,
                    StringComparison.Ordinal
                )
            select index.GetDatabaseName();

        Assert.Empty(violations);
    }

    private static IEnumerable<string> Identifiers(IEntityType entity)
    {
        var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
        yield return table.Name;
        foreach (var property in entity.GetProperties())
        {
            yield return property.GetColumnName(table) ?? "";
        }

        foreach (var index in entity.GetIndexes())
        {
            yield return index.GetDatabaseName() ?? "";
        }

        foreach (var key in entity.GetKeys())
        {
            yield return key.GetName() ?? "";
        }

        foreach (var check in entity.GetCheckConstraints())
        {
            yield return check.Name ?? "";
        }

        foreach (var foreignKey in entity.GetForeignKeys())
        {
            yield return foreignKey.GetConstraintName() ?? "";
        }
    }
}
