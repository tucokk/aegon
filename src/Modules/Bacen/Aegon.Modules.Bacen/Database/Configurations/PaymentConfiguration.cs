using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Bacen.Database.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedNever();

        builder.Property(p => p.EndToEndIdentifier)
            .HasConversion(e => e.Value, v => EndToEndIdentifier.Create(v).Value)
            .HasMaxLength(EndToEndIdentifier.Length)
            .IsFixedLength()
            .IsRequired();

        builder.Property(p => p.PayerIspb)
            .HasConversion<IspbConverter>()
            .HasMaxLength(Ispb.Length)
            .IsFixedLength()
            .IsRequired();

        builder.Property(p => p.ReceiverIspb)
            .HasConversion<IspbConverter>()
            .HasMaxLength(Ispb.Length)
            .IsFixedLength()
            .IsRequired();

        builder.Property(p => p.Amount)
            .HasPrecision(18, 2);

        builder.Property(p => p.Priority)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(p => p.ServiceLevel)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.ComplexProperty(p => p.OriginalInstruction, instruction =>
        {
            instruction.Property(i => i.Content)
                .HasColumnName("original_instruction")
                .IsRequired();

            instruction.Property(i => i.Hash)
                .HasColumnName("original_instruction_hash")
                .HasMaxLength(OriginalInstruction.HashLength)
                .IsFixedLength()
                .IsRequired();
        });

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(p => p.RejectionReason)
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(p => p.RejectionDetails)
            .HasMaxLength(105);

        builder.HasIndex(p => p.EndToEndIdentifier)
            .IsUnique();

        // The settlement timeout looks for the payments still waiting for the receiver
        builder.HasIndex(p => new { p.Status, p.AcceptedAtUtc });
    }
}
