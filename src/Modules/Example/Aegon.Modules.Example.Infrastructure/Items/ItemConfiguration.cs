using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Aegon.Modules.Example.Domain.Items;

namespace Aegon.Modules.Example.Infrastructure.Items;

internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("items");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Name).HasMaxLength(Item.NameMaxLength).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(Item.DescriptionMaxLength);
        builder.Property(i => i.CreatedAtUtc).IsRequired();
    }
}
