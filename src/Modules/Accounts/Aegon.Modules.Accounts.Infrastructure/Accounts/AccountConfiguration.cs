using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Accounts;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.ToTable("accounts", table =>
        {
            table.HasCheckConstraint(
                "ck_accounts_balance_not_negative", 
                "balance >= 0");
            
            table.HasCheckConstraint(
                "ck_accounts_reserved_amount_within_balance",
                "reserved_amount >= 0 AND reserved_amount <= balance");
        });

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.Property(a => a.Agency)
            .HasConversion(a => a.Value, v => Agency.Create(v).Value)
            .HasMaxLength(4)
            .IsRequired();

        builder.Property(a => a.Number)
            .HasConversion(n => n.Number, v => AccountNumber.Create(v).Value)
            .IsRequired();

        builder.Property(a => a.Type)
            .HasConversion<string>()
            .HasMaxLength(20);
        
        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(a => a.OpenedAtUtc)
            .IsRequired();

        builder.Property(a => a.UpdatedAtUtc);

        builder.Property(a => a.Balance)
            .HasConversion(m => m.Amount, v => Money.Create(v).Value)
            .HasColumnType("numeric(18,2)")
            .IsRequired();
        
        builder.Property(a => a.ReservedAmount)
            .HasConversion(m => m.Amount, v => Money.Create(v).Value)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Ignore(a => a.AvailableBalance);

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.Agency, a.Number })
            .IsUnique();

        builder.HasIndex(a => a.CustomerId)
            .IsUnique();

        builder.Property<uint>("Version")
            .IsRowVersion();
    }
}