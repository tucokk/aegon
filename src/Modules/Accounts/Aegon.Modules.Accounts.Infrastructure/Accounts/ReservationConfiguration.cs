using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Accounts;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .ValueGeneratedNever();

        builder.ComplexProperty(r => r.Amount, money => MoneyMapping.Configure(money, "amount"));

        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany(a => a.Reservations)
            .HasForeignKey(r => r.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.AccountId, r.ReconciliationIdentifier })
            .IsUnique();

        builder.HasIndex(r => r.ExpiresAtUtc)
            .HasFilter("status = 'Open'");

        builder.Property(r => r.Version)
            .IsConcurrencyToken();
    }
}
