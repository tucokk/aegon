using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Bacen.Database.Configurations;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Domain.Streams;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.Database;

public sealed partial class BacenDbContext(DbContextOptions<BacenDbContext> options) : DbContext(options)
{
    public DbSet<InboundMessage> InboundMessages { get; set; }
    public DbSet<OutboundMessage> OutboundMessages { get; set; }
    public DbSet<OutboundStream> OutboundStreams { get; set; }
    public DbSet<PiAccount> PiAccounts { get; set; }
    public DbSet<Payment> Payments { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Bacen);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboundMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboundMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboundStreamConfiguration());
        modelBuilder.ApplyConfiguration(new PiAccountConfiguration());
        modelBuilder.ApplyConfiguration(new PaymentConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
