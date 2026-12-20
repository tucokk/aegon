using Microsoft.EntityFrameworkCore;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Bacen.Database.Configurations;
using Aegon.Modules.Bacen.Domain.Messages;

namespace Aegon.Modules.Bacen.Database;

public sealed class BacenDbContext(DbContextOptions<BacenDbContext> options) : DbContext(options)
{
    public DbSet<InboundMessage> InboundMessages { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Bacen);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboundMessageConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
