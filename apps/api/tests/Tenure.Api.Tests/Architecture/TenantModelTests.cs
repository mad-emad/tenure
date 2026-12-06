using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Tenure.Api.Common.Hosting;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every entity type is global by the list, or organization-owned and filtered
/// (04-security.md ISO-04, ISO-16; 07-testing.md TEST-20). The model is built with no database.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class TenantModelTests
{
    [Fact]
    [Trait("Req", "ISO-16")]
    public void Every_entity_is_global_by_the_list_or_organization_owned_and_filtered()
    {
        using var services = CommandHost.Create();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var global = EndpointCatalog.AllowList("allowed-global-entities.txt");

        var violations = db.GetService<IDesignTimeModel>()
            .Model.GetEntityTypes()
            .Where(entity => !entity.IsOwned())
            .SelectMany(entity => Violations(entity, global));

        Assert.Empty(violations);
    }

    [Fact]
    [Trait("Req", "ISO-16")]
    public void The_tenant_save_interceptor_is_registered()
    {
        using var services = CommandHost.Create();
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var interceptors = db.GetService<IDbContextOptions>()
            .FindExtension<CoreOptionsExtension>()
            ?.Interceptors
            ?? [];

        Assert.Contains(interceptors, i => i is TenantSaveChangesInterceptor);
    }

    private static IEnumerable<string> Violations(IEntityType entity, IReadOnlySet<string> global)
    {
        var table = entity.GetTableName() ?? entity.Name;
        if (global.Contains(table))
        {
            yield break;
        }

        if (!typeof(ITenantOwned).IsAssignableFrom(entity.ClrType))
        {
            yield return $"{table}: not ITenantOwned and not in allowed-global-entities.txt";
            yield break;
        }

        if (entity.FindProperty(nameof(ITenantOwned.OrganizationId)) is not { IsNullable: false })
        {
            yield return $"{table}: organization_id is missing or nullable";
        }

        if (
            !entity
                .GetForeignKeys()
                .Any(fk =>
                    fk.PrincipalEntityType.ClrType == typeof(Organization)
                    && fk.Properties is [{ Name: nameof(ITenantOwned.OrganizationId) }]
                    && fk.DeleteBehavior == DeleteBehavior.Cascade
                )
        )
        {
            yield return $"{table}: no cascading foreign key to organizations";
        }

        var filter = entity
            .GetDeclaredQueryFilters()
            .FirstOrDefault(f =>
                string.Equals(f.Key, ModelConventions.TenantFilter, StringComparison.Ordinal)
            );
        if (filter?.Expression is null || !ReadsCurrentOrganization(filter.Expression))
        {
            yield return $"{table}: no organization query filter";
        }
    }

    private static bool ReadsCurrentOrganization(Expression expression)
    {
        var finder = new CurrentOrganizationFinder();
        finder.Visit(expression);
        return finder.Found;
    }

    private sealed class CurrentOrganizationFinder : ExpressionVisitor
    {
        public bool Found { get; private set; }

        protected override Expression VisitMember(MemberExpression node)
        {
            Found |=
                node.Member.DeclaringType == typeof(AppDbContext)
                && string.Equals(
                    node.Member.Name,
                    nameof(AppDbContext.CurrentOrganizationId),
                    StringComparison.Ordinal
                );
            return base.VisitMember(node);
        }
    }
}
