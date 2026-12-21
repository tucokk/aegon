using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Streams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Bacen.Database.Configurations;

internal sealed class OutboundStreamConfiguration : IEntityTypeConfiguration<OutboundStream>
{
    public void Configure(EntityTypeBuilder<OutboundStream> builder)
    {
        builder.ToTable("outbound_streams");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .ValueGeneratedNever();

        builder.Property(s => s.Ispb)
            .HasConversion<IspbConverter>()
            .HasMaxLength(Ispb.Length)
            .IsFixedLength()
            .IsRequired();

        builder.Property(s => s.CurrentToken)
            .HasMaxLength(PullToken.Length)
            .IsRequired();

        builder.Property(s => s.PreviousToken)
            .HasMaxLength(PullToken.Length);

        builder.Property(s => s.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(s => s.CreatedAtUtc)
            .IsRequired();

        builder.Property(s => s.LastActivityAtUtc)
            .IsRequired();

        builder.HasIndex(s => s.CurrentToken)
            .IsUnique();

        builder.HasIndex(s => s.PreviousToken);

        builder.HasIndex(s => new { s.Ispb, s.Status, s.LastActivityAtUtc });
    }
}
