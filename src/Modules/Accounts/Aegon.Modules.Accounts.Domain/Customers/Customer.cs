using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers.Events;

namespace Aegon.Modules.Accounts.Domain.Customers;

public sealed class Customer : Entity
{
    private Customer()
    {
    }
    
    public Guid Id { get; private init; }
    public string Name { get; private set; }
    public string? TradingName { get; private set; }
    public Document Document { get; private init; }
    public Address Address { get; private set; }
    public CustomerStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private init; }
    public DateTime? UpdatedAtUtc { get; private set; }
    public DateTime? InactivatedAtUtc { get; private set; }

    public bool Deleted { get; private set; }

    public long Version { get; private set; }

    public static Result<Customer> Create(
        string name,
        string? tradingName,
        Document document,
        Address address,
        DateTime utcNow)
    {

        Error? validationError = ValidateCreation(document, name, tradingName);
        if (validationError != null)
        {
            return validationError;
        }
        
        Customer customer = new()
        {
            Id = Guid.CreateVersion7(),
            Document = document,
            Name = name.Trim(),
            TradingName = string.IsNullOrWhiteSpace(tradingName) ? null : tradingName.Trim(),
            Address = address,
            CreatedAtUtc = utcNow,
            Status = CustomerStatus.Active
        };
        
        customer.Raise(new CustomerCreatedDomainEvent(customer.Id));

        return customer;
    }

    public Result Inactivate(DateTime utcNow)
    {
        if (Status.IsInactive)
        {
            return CustomerErrors.AlreadyInactive;
        }
        
        InactivatedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
        Status = CustomerStatus.Inactive;
        
        Raise(new CustomerInactivatedDomainEvent(Id));

        return Result.Success();
    }

    public Result Reactivate(DateTime utcNow)
    {
        if (!Status.IsInactive)
        {
            return CustomerErrors.InvalidStatus;
        }

        Status = CustomerStatus.Active;
        UpdatedAtUtc = utcNow;
        InactivatedAtUtc = null;
        
        Raise(new CustomerReactivatedDomainEvent(Id));

        return Result.Success();
    }

    private static Error? ValidateCreation(Document document, string name, string? tradingName)
    {
        if (string.IsNullOrWhiteSpace(name.Trim()))
        {
            return CustomerErrors.NameRequired;
        }

        if (name.Trim().Length > CustomerConstants.MaxNameLength)
        {
            return CustomerErrors.NameTooLong(CustomerConstants.MaxNameLength);
        }

        if (document.Type.IsCnpj && string.IsNullOrWhiteSpace(tradingName?.Trim()))
        {
            return CustomerErrors.TradingNameRequired;
        }

        if (tradingName?.Trim().Length > CustomerConstants.MaxTradingNameLength)
        {
            return CustomerErrors.TradingNameTooLong(CustomerConstants.MaxTradingNameLength);
        }

        if (document.Type.IsCpf && !string.IsNullOrWhiteSpace(tradingName))
        {
            return CustomerErrors.InvalidTradingName;
        }

        return null;
    }
}