using Anastasya.Shared.Application.Abstractions;
using Anastasya.Shared.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Anastasya.Shared.Infrastructure.Persistence;

// Turns deletes of ISoftDeletable into updates, then stamps the audit fields. The order matters: a soft delete is
// also an update, so it records who did it
public sealed class AuditInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public AuditInterceptor(ICurrentUser currentUser, TimeProvider timeProvider)
    {
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Apply(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = _timeProvider.GetUtcNow();

        foreach (var entry in context.ChangeTracker.Entries<ISoftDeletable>().ToList())
        {
            if (entry.State == EntityState.Deleted)
            {
                SoftDelete(entry, now);
            }
        }

        foreach (var entry in context.ChangeTracker.Entries<IAuditable>().ToList())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(IAuditable.CreatedAt)).CurrentValue = now;
                entry.Property(nameof(IAuditable.CreatedBy)).CurrentValue = _currentUser.Id;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(IAuditable.UpdatedAt)).CurrentValue = now;
                entry.Property(nameof(IAuditable.UpdatedBy)).CurrentValue = _currentUser.Id;
            }
        }
    }

    private static void SoftDelete(EntityEntry entry, DateTimeOffset now)
    {
        // Unchanged first, so only the columns set below end up in the UPDATE
        entry.State = EntityState.Unchanged;
        entry.Property(nameof(ISoftDeletable.IsDeleted)).CurrentValue = true;
        entry.Property(nameof(ISoftDeletable.DeletedAt)).CurrentValue = now;

        // Owned values are deleted along with their owner: without this their columns would be set to null
        foreach (var owned in entry.References.Select(r => r.TargetEntry).OfType<EntityEntry>())
        {
            if (owned.Metadata.IsOwned() && owned.State == EntityState.Deleted)
            {
                owned.State = EntityState.Unchanged;
            }
        }
    }
}
