using Microsoft.EntityFrameworkCore;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Accounts.Application.Abstractions.Data;

namespace Aegon.Modules.Accounts.Infrastructure.Database;

public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
    : DbContext(options), IUnitOfWork, IApplicationDbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Accounts);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
