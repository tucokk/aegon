using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Aegon.Modules.Accounts.Infrastructure.Database;

/// <summary>
/// PostgreSQL has no automatic row version, so every modified entity that has a <c>long Version</c>
/// concurrency token has it incremented by one before it is saved (new entities start at 0).
/// EF Core compares the original value in the UPDATE, which gives optimistic locking.
/// </summary>
internal sealed class VersionInterceptor : SaveChangesInterceptor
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

        foreach (EntityEntry entry in context.ChangeTracker.Entries().Where(e => e.State == EntityState.Modified))
        {
            PropertyEntry? version = entry.Properties.FirstOrDefault(p =>
                p.Metadata.Name == VersionPropertyName && p.Metadata.ClrType == typeof(long));

            if (version is not null)
            {
                version.CurrentValue = (long)version.OriginalValue! + 1;
            }
        }
    }
}
