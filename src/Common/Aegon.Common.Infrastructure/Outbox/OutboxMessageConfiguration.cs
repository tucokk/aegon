using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Common.Infrastructure.Outbox;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(om => om.Id);
        builder.Property(om => om.Content).HasMaxLength(2000).HasColumnType("jsonb");
        builder.Property(om => om.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(om => om.Attempts).IsRequired();
        builder.Property(om => om.TraceContext).HasMaxLength(128);
        builder.HasIndex(om => new { om.Status, om.OccurredAtUtc });
    }
}