using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Tenure.Api.Common.Activity;

namespace Tenure.Api.Common.Tenancy;

/// <summary>
/// Stamps and guards <c>OrganizationId</c> on every save (05-architecture.md §3.6 item 4,
/// 04-security.md ISO-08). Every throw here is a programming error: it answers 500.
/// </summary>
public sealed class TenantSaveChangesInterceptor(TenantContext tenant) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        Guard(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Guard(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Guard(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (
                entry.Entity is AuditEvent
                && entry.State is EntityState.Modified or EntityState.Deleted
            )
            {
                throw new InvalidOperationException("Audit events are append-only (SEC-80).");
            }

            if (
                entry.Entity is not ITenantOwned
                || entry.State is EntityState.Unchanged or EntityState.Detached
            )
            {
                continue;
            }

            var current = tenant.OrganizationId
                ?? throw new InvalidOperationException(
                    $"A {entry.Metadata.ClrType.Name} was saved while no organization is entered."
                );
            var property = entry.Property(nameof(ITenantOwned.OrganizationId));

            switch (entry.State)
            {
                case EntityState.Added:
                    Stamp(property, current, entry);
                    break;
                case EntityState.Modified or EntityState.Deleted:
                    if ((Guid)property.OriginalValue! != current || property.IsModified)
                    {
                        throw new InvalidOperationException(
                            $"A {entry.Metadata.ClrType.Name} of another organization was changed."
                        );
                    }
                    break;
            }
        }
    }

    private static void Stamp(PropertyEntry property, Guid current, EntityEntry entry)
    {
        var value = (Guid)property.CurrentValue!;
        if (value == Guid.Empty)
        {
            property.CurrentValue = current;
        }
        else if (value != current)
        {
            throw new InvalidOperationException(
                $"A {entry.Metadata.ClrType.Name} was added for another organization."
            );
        }
    }
}
