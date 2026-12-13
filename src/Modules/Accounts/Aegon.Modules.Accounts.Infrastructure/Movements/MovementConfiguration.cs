using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Movements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Movements;

internal sealed class MovementConfiguration : IEntityTypeConfiguration<Movement>
{
    public void Configure(EntityTypeBuilder<Movement> builder)
    {
        builder.ToTable("movements", table =>
        {
            table.HasCheckConstraint("ck_movements_amount_positive", "amount > 0");
        });

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedNever();

        builder.Property(m => m.Type)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.Identifier)
            .HasMaxLength(Movement.MaxIdentifierLength)
            .IsRequired();

        builder.Property(m => m.Amount)
            .HasConversion(m => m.Amount, v => Money.Create(v).Value)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(m => m.BalanceAfter)
            .HasConversion(m => m.Amount, v => Money.Create(v).Value)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(m => m.OccurredAtUtc)
            .IsRequired();

        builder.HasOne<Account>()
            .WithMany()
            .HasForeignKey(m => m.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
        
        // The identifier is unique per account and type
        builder.HasIndex(m => new { m.AccountId, m.Type, m.Identifier })
            .IsUnique();

        // Supports the statement: the movements of an account, newest first, within a time window
        builder.HasIndex(m => new { m.AccountId, m.OccurredAtUtc })
            .IsDescending(false, true);

        builder.HasIndex(m => new { m.AccountId, m.OccurredAtUtc })
            .IsDescending(false, true);
    }
}