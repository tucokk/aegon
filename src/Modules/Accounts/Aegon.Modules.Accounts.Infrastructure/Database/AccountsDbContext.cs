using Microsoft.EntityFrameworkCore;
using Aegon.Common.Infrastructure.Inbox;
using Aegon.Common.Infrastructure.Outbox;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Infrastructure.Accounts;
using Aegon.Modules.Accounts.Infrastructure.Accounts.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database.Converters;

namespace Aegon.Modules.Accounts.Infrastructure.Database;

public sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options)
    : DbContext(options), IUnitOfWork, IApplicationDbContext
{
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<AccountMovement> AccountMovements { get; set; }
    public DbSet<Reservation> Reservations { get; set; }

    internal const string AccountNumberSequenceName = "account_number_seq";
    internal const string AccountNumberSequence = Schemas.Accounts + "." + AccountNumberSequenceName;

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<ReconciliationIdentifier>()
            .HaveConversion<ReconciliationIdentifierConverter>()
            .HaveMaxLength(ReconciliationIdentifier.MaxLength);

        configurationBuilder.Properties<Document>()
            .HaveConversion<DocumentConverter>()
            .HaveMaxLength(14);

        configurationBuilder.Properties<Agency>()
            .HaveConversion<AgencyConverter>()
            .HaveMaxLength(Agency.Length);

        configurationBuilder.Properties<AccountNumber>()
            .HaveConversion<AccountNumberConverter>()
            .HaveMaxLength(AccountNumberConverter.Length);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Accounts);

        modelBuilder.HasSequence<long>(AccountNumberSequenceName, Schemas.Accounts)
            .StartsAt(1)
            .IncrementsBy(1)
            .HasMin(1)
            .HasMax(99_999_999);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());
        modelBuilder.ApplyConfiguration(new AccountMovementConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());

        base.OnModelCreating(modelBuilder);
    }
}
