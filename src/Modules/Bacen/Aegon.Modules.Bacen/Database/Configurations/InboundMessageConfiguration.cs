using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Bacen.Database.Configurations;

internal sealed class InboundMessageConfiguration : IEntityTypeConfiguration<InboundMessage>
{
    public void Configure(EntityTypeBuilder<InboundMessage> builder)
    {
        builder.ToTable("inbound_messages");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedNever();

        builder.Property(m => m.ResourceId)
            .HasConversion(r => r.Value, v => ResourceId.Create(v).Value)
            .HasMaxLength(ResourceId.Length)
            .IsRequired();

        builder.Property(m => m.Ispb)
            .HasMaxLength(InboundMessage.IspbLength)
            .IsFixedLength()
            .IsRequired();

        builder.Property(m => m.Content)
            .IsRequired();

        builder.Property(m => m.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.ReceivedAtUtc)
            .IsRequired();

        builder.HasIndex(m => m.ResourceId)
            .IsUnique();
    }
}
