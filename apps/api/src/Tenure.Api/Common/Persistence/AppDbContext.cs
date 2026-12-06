using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Tenancy;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// The application's one database context (05-architecture.md §3.8). Business entities have no
/// <c>DbSet</c> property; code uses <c>Set&lt;T&gt;()</c> and configurations are discovered
/// (API-27). The tenant filter reads <see cref="CurrentOrganizationId"/> per query (§3.6).
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, TenantContext tenant)
    : DbContext(options),
        IDataProtectionKeyContext
{
    /// <summary>The current organization, or <see cref="Guid.Empty"/>, which matches no row.</summary>
    public Guid CurrentOrganizationId => tenant.OrganizationId ?? Guid.Empty;

    /// <summary>
    /// The current organization's own row. Organizations are a global type with no filter, so code
    /// that reads its own organization goes through this, never through <c>Set</c> alone.
    /// </summary>
    public IQueryable<Organization> CurrentOrganization =>
        Set<Organization>().Where(o => o.Id == CurrentOrganizationId);

    /// <summary>The session key ring (04-security.md SEC-11); the only <c>DbSet</c> property (API-27).</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        ModelConventions.ConfigureConventions(configurationBuilder);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ModelConventions.Apply(modelBuilder, this);
    }
}
