using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Customers;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.Name)
            .HasMaxLength(Customer.MaxNameLength)
            .IsRequired();

        builder.Property(c => c.TradeName)
            .HasMaxLength(Customer.MaxTradeNameLength);

        builder.Property(c => c.Document)
            .HasConversion(d => d.Value, v => Document.Create(v).Value)
            .HasMaxLength(Document.CnpjLength);

        builder.Property(c => c.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(c => c.Document)
            .IsUnique();
    }
}