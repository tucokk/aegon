using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Accounts;

internal sealed class AccountMovementConfiguration : IEntityTypeConfiguration<AccountMovement>
{
    public void Configure(EntityTypeBuilder<AccountMovement> builder)
    {
        builder.ToTable("account_movements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedNever();

        builder.Property(m => m.Type)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();

        builder.ComplexProperty(m => m.Amount, money => MoneyMapping.Configure(money, "amount"));
        builder.ComplexProperty(m => m.BalanceAfter, money => MoneyMapping.Configure(money, "balance_after"));

        builder.HasOne<Account>()
            .WithMany(a => a.Movements)
            .HasForeignKey(m => m.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => new { m.AccountId, m.Type, m.ReconciliationIdentifier })
            .IsUnique();

        builder.HasIndex(m => new { m.AccountId, m.OccurredAtUtc })
            .IsDescending(false, true);
    }
}
