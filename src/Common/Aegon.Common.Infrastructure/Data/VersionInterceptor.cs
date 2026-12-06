using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Aegon.Common.Infrastructure.Data;

/// <summary>
/// Optimistic locking for every entity that has a <c>long Version</c> property mapped with
/// <c>IsConcurrencyToken()</c>. PostgreSQL has no automatic row version, so a modified entity has its version
/// incremented by one before it is saved (new entities start at 0). EF Core compares the original value in the
/// UPDATE, so a concurrent writer gets a <c>DbUpdateConcurrencyException</c>.
/// The version only moves when something in that same entity changes.
/// </summary>
public sealed class VersionInterceptor : SaveChangesInterceptor
{
    private const string VersionPropertyName = "Version";

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        IncrementVersions(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        IncrementVersions(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void IncrementVersions(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        context.ChangeTracker.DetectChanges();

        TouchVersionedOwnersOfChangedChildren(context);

        foreach (EntityEntry entry in context.ChangeTracker.Entries().Where(e => e.State == EntityState.Modified))
        {
            PropertyEntry? version = FindVersion(entry);

            if (version is not null)
            {
                version.CurrentValue = (long)version.OriginalValue! + 1;
            }
        }
    }

    /// <summary>
    /// A child that is added or modified (e.g. a Reservation) is a change to its aggregate root, even when no
    /// column of the root changed. Without this, the root would not be written and its version never checked,
    /// so two concurrent changes to the same aggregate could both succeed.
    /// </summary>
    private static void TouchVersionedOwnersOfChangedChildren(DbContext context)
    {
        List<EntityEntry> trackedEntries = context.ChangeTracker.Entries().ToList();

        foreach (EntityEntry child in trackedEntries.Where(e => e.State is EntityState.Added or EntityState.Modified))
        {
            foreach (IForeignKey foreignKey in child.Metadata.GetForeignKeys())
            {
                if (foreignKey.Properties.Count != 1 || foreignKey.PrincipalKey.Properties.Count != 1)
                {
                    continue;
                }

                object? ownerKey = child.Property(foreignKey.Properties[0].Name).CurrentValue;
                string ownerKeyName = foreignKey.PrincipalKey.Properties[0].Name;

                EntityEntry? owner = trackedEntries.FirstOrDefault(e =>
                    e.Metadata == foreignKey.PrincipalEntityType
                    && e.State is EntityState.Unchanged or EntityState.Modified
                    && Equals(e.Property(ownerKeyName).CurrentValue, ownerKey));

                PropertyEntry? ownerVersion = owner is null ? null : FindVersion(owner);

                if (ownerVersion is not null)
                {
                    ownerVersion.IsModified = true;
                }
            }
        }
    }

    private static PropertyEntry? FindVersion(EntityEntry entry) =>
        entry.Properties.FirstOrDefault(p =>
            p.Metadata.Name == VersionPropertyName && p.Metadata.ClrType == typeof(long));
}
