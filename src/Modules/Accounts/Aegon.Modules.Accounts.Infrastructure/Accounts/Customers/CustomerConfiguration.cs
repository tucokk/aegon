using Aegon.Modules.Accounts.Domain.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aegon.Modules.Accounts.Infrastructure.Accounts.Customers;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedNever();

        builder.Property(c => c.Name)
            .HasMaxLength(CustomerConstants.MaxNameLength)
            .IsRequired();

        builder.Property(c => c.TradingName)
            .HasMaxLength(CustomerConstants.MaxTradingNameLength);

        builder.ComplexProperty(c => c.Address, address =>
        {
            address.Property(a => a.PostalCode)
                .HasMaxLength(Address.PostalCodeLength)
                .IsRequired();
            
            address.Property(a => a.State)
                .HasMaxLength(Address.StateLength)
                .IsRequired();
            
            address.Property(a => a.City)
                .HasMaxLength(Address.MaxCityLength)
                .IsRequired();
            
            address.Property(a => a.Street)
                .HasMaxLength(Address.MaxStreetLength)
                .IsRequired();
        });

        builder.Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasIndex(c => c.Document)
            .IsUnique();

        builder.Property(c => c.Deleted)
            .HasDefaultValue(false);

        builder.HasQueryFilter(c => !c.Deleted);

        builder.Property(c => c.Version)
            .IsConcurrencyToken();
    }
}
