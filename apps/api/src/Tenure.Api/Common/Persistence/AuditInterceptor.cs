using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Tenure.Api.Common.Auth;

namespace Tenure.Api.Common.Persistence;

/// <summary>
/// Sets the audit columns of every <see cref="IAudited"/> row from <see cref="TimeProvider"/> and
/// the signed-in person (05-architecture.md API-29). A system save leaves the actor columns null.
/// </summary>
public sealed class AuditInterceptor(TimeProvider clock, CurrentUser user) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = clock.GetUtcNow();
        var actor = user.ActorId;
        foreach (var entry in context.ChangeTracker.Entries<IAudited>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(IAudited.CreatedAt)).CurrentValue = now;
                entry.Property(nameof(IAudited.CreatedBy)).CurrentValue = actor;
                entry.Property(nameof(IAudited.UpdatedAt)).CurrentValue = now;
                entry.Property(nameof(IAudited.UpdatedBy)).CurrentValue = actor;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(IAudited.UpdatedAt)).CurrentValue = now;
                entry.Property(nameof(IAudited.UpdatedBy)).CurrentValue = actor;
            }
        }

        foreach (var entry in context.ChangeTracker.Entries<ICreationStamped>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(ICreationStamped.CreatedAt)).CurrentValue = now;
                entry.Property(nameof(ICreationStamped.CreatedBy)).CurrentValue = actor;
            }
        }
    }
}
