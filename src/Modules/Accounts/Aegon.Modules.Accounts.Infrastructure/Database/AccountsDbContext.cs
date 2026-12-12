using Microsoft.EntityFrameworkCore;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Domain.Movements;
using Aegon.Modules.Accounts.Infrastructure.Accounts;
using Aegon.Modules.Accounts.Infrastructure.Customers;
using Aegon.Modules.Accounts.Infrastructure.Movements;

namespace Aegon.Modules.Accounts.Infrastructure.Database;

public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
    : DbContext(options), IUnitOfWork, IApplicationDbContext
{
    public const string AccountNumberSequence = "account_number_seq";
    
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Movement> Movements { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Accounts);

        modelBuilder.HasSequence<long>(AccountNumberSequence, Schemas.Accounts)
            .StartsAt(AccountNumber.MinNumber)
            .HasMax(AccountNumber.MaxNumber);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());

        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new MovementConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
