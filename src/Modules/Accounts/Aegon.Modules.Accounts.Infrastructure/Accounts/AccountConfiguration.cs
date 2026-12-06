using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Accounts;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(a => a.Balance, money => MoneyMapping.Configure(money, "balance"));

        builder.Property(a => a.Agency)
            .HasMaxLength(4)
            .IsRequired();

        builder.Property(a => a.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Navigation(a => a.Movements)
            .HasField("_accountMovements");

        builder.Navigation(a => a.Reservations)
            .HasField("_reservations");

        builder.HasIndex(a => new { a.Agency, a.AccountNumber })
            .IsUnique();

        builder.HasIndex(a => new { a.CustomerId, a.Type })
            .IsUnique();

        builder.Property(a => a.Deleted)
            .HasDefaultValue(false);

        builder.HasQueryFilter(a => !a.Deleted);

        builder.Property(a => a.Version)
            .IsConcurrencyToken();
    }
}
