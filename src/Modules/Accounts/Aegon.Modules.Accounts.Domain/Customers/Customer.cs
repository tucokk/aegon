using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers.Events;

namespace Aegon.Modules.Accounts.Domain.Customers;

public sealed class Customer : Entity
{
    public const int MaxNameLength = 140;
    
    private Customer()
    {
    }
    
    public Guid Id { get; private init; }
    public Document Document { get; private init; }
    public string Name { get; private init; }
    public DateTime CreatedAtUtc { get; private init; }

    public static Result<Customer> Create(Document document, string name, DateTime utcNow)
    {
        Error? validationError = ValidateCreation(name);
        if (validationError is not null)
        {
            return validationError;
        }
        
        Customer customer = new()
        {
            Id = Guid.CreateVersion7(),
            Document = document,
            Name = name,
            CreatedAtUtc = utcNow
        };
        
        customer.Raise(new CustomerCreatedDomainEvent(customer.Id));

        return customer;
    }

    private static Error? ValidateCreation(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CustomerErrors.NameRequired;
        }

        if (name.Length > MaxNameLength)
        {
            return CustomerErrors.NameTooLong(MaxNameLength);
        }

        return null;
    }
}