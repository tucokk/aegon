using Microsoft.EntityFrameworkCore;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Example.Application.Abstractions.Data;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Infrastructure.Items;

namespace Aegon.Modules.Example.Infrastructure.Database;

public sealed class ExampleDbContext(DbContextOptions<ExampleDbContext> options)
    : DbContext(options), IUnitOfWork, IApplicationDbContext
{
    public DbSet<Item> Items { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Example);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new ItemConfiguration());
    }
}
