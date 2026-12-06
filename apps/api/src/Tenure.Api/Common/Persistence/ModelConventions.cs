using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The whole-model conventions of 05-architecture.md API-28 and API-30. An entity configuration
/// states only what differs from these.
/// </summary>
public static class ModelConventions
{
    public const string TenantFilter = "tenant";
    public const string CaseInsensitive = "case_insensitive";
    private const int MaxIdentifierLength = 63;

    // Filtered unique indexes on a state carry no field in common.conflict (API-18).
    private static readonly string[] StateIndexSuffixes =
    [
        "_open",
        "_waiting",
        "_active",
        "_single",
        "_upload",
    ];

    public static void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Every enum as its PascalCase member name in varchar(32) (03-data-model.md DM-21).
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(32);
        // Money is numeric(14,2) unless a configuration states another precision (DM-19).
        configurationBuilder.Properties<decimal>().HavePrecision(14, 2);
    }

    public static void Apply(ModelBuilder modelBuilder, AppDbContext context)
    {
        // The case-insensitive collation for unique names (DM-25), declared once for the model.
        modelBuilder.HasCollation(
            CaseInsensitive,
            locale: "und-u-ks-level2",
            provider: "icu",
            deterministic: false
        );

        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            ApplyToEntity(modelBuilder, entityType, context);
        }

        foreach (
            var foreignKey in modelBuilder
                .Model.GetEntityTypes()
                .SelectMany(e => e.GetForeignKeys())
        )
        {
            // NO ACTION between records unless a configuration says otherwise (DM-10).
            if (
                ((IConventionForeignKey)foreignKey).GetDeleteBehaviorConfigurationSource()
                != ConfigurationSource.Explicit
            )
            {
                foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
            }

            NameForeignKey(foreignKey);
        }

        foreach (var index in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetIndexes()))
        {
            // Unique indexes are named ux_<table>_<columns> (DM-3).
            var name = index.GetDatabaseName();
            if (
                index.IsUnique
                && name is not null
                && name.StartsWith("ix_", StringComparison.Ordinal)
            )
            {
                index.SetDatabaseName(string.Concat("ux_", name.AsSpan(3)));
            }
        }
    }

    // fk_<table>_<referenced table>_<columns> (DM-3), set once every table name is plural;
    // PostgreSQL keeps 63 characters, and DM-3 says code never relies on a cut name.
    private static void NameForeignKey(IMutableForeignKey foreignKey)
    {
        var table = foreignKey.DeclaringEntityType.GetTableName();
        var principal = foreignKey.PrincipalEntityType.GetTableName();
        if (table is null || principal is null)
        {
            return;
        }

        var columns = string.Join('_', foreignKey.Properties.Select(p => p.GetColumnName()));
        var name = $"fk_{table}_{principal}_{columns}";
        foreignKey.SetConstraintName(
            name.Length <= MaxIdentifierLength ? name : name[..MaxIdentifierLength]
        );
    }

    /// <summary>The camelCase field a violated unique index stands for, or null for a state index (API-18).</summary>
    public static string? ConflictField(IModel model, string constraintName)
    {
        if (StateIndexSuffixes.Any(s => constraintName.EndsWith(s, StringComparison.Ordinal)))
        {
            return null;
        }

        var index = model
            .GetEntityTypes()
            .SelectMany(e => e.GetIndexes())
            .FirstOrDefault(i =>
                string.Equals(i.GetDatabaseName(), constraintName, StringComparison.Ordinal)
            );
        if (index is null)
        {
            return null;
        }

        var name = index.Properties[^1].Name;
        if (
            name.StartsWith("Normalized", StringComparison.Ordinal)
            && name.Length > "Normalized".Length
        )
        {
            name = name["Normalized".Length..];
        }

        return char.ToLowerInvariant(name[0]) + name[1..];
    }

    /// <summary>English plural of a snake_case noun phrase's last word.</summary>
    public static string Pluralize(string name)
    {
        if (name.Length > 0 && name[^1] == 's' && !name.EndsWith("ss", StringComparison.Ordinal))
        {
            return name;
        }

        if (
            name.Length > 1
            && name[^1] == 'y'
            && !"aeiou".Contains(name[^2], StringComparison.Ordinal)
        )
        {
            return string.Concat(name.AsSpan(0, name.Length - 1), "ies");
        }

        return
            name.EndsWith("ss", StringComparison.Ordinal)
            || name[^1] == 'x'
            || name.EndsWith("ch", StringComparison.Ordinal)
            || name.EndsWith("sh", StringComparison.Ordinal)
            ? name + "es"
            : name + "s";
    }

    private static void ApplyToEntity(
        ModelBuilder modelBuilder,
        IMutableEntityType entityType,
        AppDbContext context
    )
    {
        // Tables are plural nouns (DM-2); the naming package gives the singular snake_case
        // name of the class, which this makes plural.
        if (entityType.GetTableName() is { } table && !entityType.IsOwned())
        {
            entityType.SetTableName(Pluralize(table));
        }

        var clrType = entityType.ClrType;
        if (typeof(ITenantOwned).IsAssignableFrom(clrType))
        {
            ApplyTenant(modelBuilder, clrType, context);
        }

        if (
            typeof(IHasStatus).IsAssignableFrom(clrType)
            && entityType.FindProperty(IHasStatus.PropertyName) is { } status
        )
        {
            status.IsConcurrencyToken = true;
        }
    }

    private static void ApplyTenant(ModelBuilder modelBuilder, Type clrType, AppDbContext context)
    {
        var builder = modelBuilder.Entity(clrType);

        // ON DELETE CASCADE from every tenant-owned table to its organization (DM-7).
        builder
            .HasOne(typeof(Organization))
            .WithMany()
            .HasForeignKey(nameof(ITenantOwned.OrganizationId))
            .OnDelete(DeleteBehavior.Cascade);

        // e => e.OrganizationId == context.CurrentOrganizationId; EF Core reads the context member
        // per query, so each scope sees its own organization (§3.6 item 3).
        var entity = Expression.Parameter(clrType, "e");
        var filter = Expression.Lambda(
            Expression.Equal(
                Expression.Property(entity, nameof(ITenantOwned.OrganizationId)),
                Expression.Property(
                    Expression.Constant(context),
                    nameof(AppDbContext.CurrentOrganizationId)
                )
            ),
            entity
        );
        builder.HasQueryFilter(TenantFilter, filter);
    }
}
