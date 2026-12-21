using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Bacen.Database.Configurations;

internal sealed class PiAccountConfiguration : IEntityTypeConfiguration<PiAccount>
{
    public void Configure(EntityTypeBuilder<PiAccount> builder)
    {
        builder.ToTable("pi_accounts");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id)
            .ValueGeneratedNever();

        builder.Property(a => a.Ispb)
            .HasConversion<IspbConverter>()
            .HasMaxLength(Ispb.Length)
            .IsFixedLength()
            .IsRequired();

        builder.Property(a => a.Balance)
            .HasPrecision(18, 2);

        builder.Property(a => a.BlockedAmount)
            .HasPrecision(18, 2);

        builder.Property(a => a.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasIndex(a => a.Ispb)
            .IsUnique();
    }
}
