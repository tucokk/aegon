using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Streams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Bacen.Database.Configurations;

internal sealed class OutboundMessageConfiguration : IEntityTypeConfiguration<OutboundMessage>
{
    public void Configure(EntityTypeBuilder<OutboundMessage> builder)
    {
        builder.ToTable("outbound_messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedNever();

        builder.Property(m => m.Sequence)
            .UseIdentityAlwaysColumn();

        builder.Property(m => m.ResourceId)
            .HasConversion(r => r.Value, v => ResourceId.Create(v).Value)
            .HasMaxLength(ResourceId.Length)
            .IsRequired();

        builder.Property(m => m.Ispb)
            .HasConversion<IspbConverter>()
            .HasMaxLength(Ispb.Length)
            .IsFixedLength()
            .IsRequired();

        builder.Property(m => m.Definition)
            .HasMaxLength(35);

        builder.Property(m => m.Content)
            .IsRequired();

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.PullToken)
            .HasMaxLength(PullToken.Length);

        builder.Property(m => m.EnqueuedAtUtc)
            .IsRequired();

        builder.HasIndex(m => m.ResourceId)
            .IsUnique();

        builder.HasIndex(m => new { m.Ispb, m.Status, m.Sequence });

        builder.HasIndex(m => new { m.StreamId, m.PullToken });
    }
}
