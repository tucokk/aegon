using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Customers;

public sealed class Customer : Entity
{
    public const int MaxNameLength = 140;
    public const int MaxTradeNameLength = 140;
    
    private Customer()
    {
    }
    
    public Guid Id { get; private init; }
    public Document Document { get; private init; } = null!;
    public string Name { get; private init; } = null!;
    public string? TradeName { get; private init; }
    public DateTime CreatedAtUtc { get; private init; }

    public static Result<Customer> Create(Document document, string name, DateTime utcNow, string? tradeName = null)
    {
        string? normalizedTradeName = string.IsNullOrWhiteSpace(tradeName) ? null : tradeName.Trim();
        
        Error? validationError = ValidateCreation(document, name, normalizedTradeName);
        if (validationError is not null)
        {
            return validationError;
        }
        
        Customer customer = new()
        {
            Id = Guid.CreateVersion7(),
            Document = document,
            Name = name,
            TradeName = normalizedTradeName,
            CreatedAtUtc = utcNow
        };
        
        return customer;
    }

    private static Error? ValidateCreation(Document document, string name, string? tradeName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return CustomerErrors.NameRequired;
        }

        if (name.Length > MaxNameLength)
        {
            return CustomerErrors.NameTooLong(MaxNameLength);
        }

        if (tradeName is not null)
        {
            if (document.Type.IsCpf)
            {
                return CustomerErrors.TradeNameNotAllowed;
            }

            if (tradeName.Length > MaxTradeNameLength)
            {
                return CustomerErrors.TradeNameTooLong(MaxTradeNameLength);
            }
        }

        return null;
    }
}