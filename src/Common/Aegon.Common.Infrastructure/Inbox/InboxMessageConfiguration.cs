using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Common.Infrastructure.Inbox;

public sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_messages");
        builder.HasKey(im => im.Id);
        builder.Property(im => im.Content).HasMaxLength(2000).HasColumnType("jsonb");
        builder.Property(im => im.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(im => im.Attempts).IsRequired();
        builder.Property(im => im.TraceContext).HasMaxLength(128);
        builder.HasIndex(im => new { im.Status, im.OccurredAtUtc });
    }
}
