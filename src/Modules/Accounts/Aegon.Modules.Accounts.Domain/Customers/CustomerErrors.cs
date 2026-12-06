using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers;

public static class CustomerErrors
{
    public static Error NotFound(Guid customerId) => Error.NotFound(
        "Customers.NotFound",
        $"The customer with the identifier {customerId} was not found.");

    public static Error InvalidStatus => Error.Validation(
        "Customers.InvalidStatus",
        "The customer status does not permit to perform this operation.");
    
    public static Error TradingNameRequired => Error.Validation(
        "Customers.TradingNameRequired",
        "The trading name is required for business accounts.");
    
    public static Error NameRequired => Error.Validation(
        "Customers.NameRequired",
        "The name is required.");
    
    public static Error NameTooLong(int length) => Error.Validation(
        "Customers.NameTooLong",
        $"The customer name must not exceed {length} characters.");
    
    public static Error TradingNameTooLong(int length) => Error.Validation(
        "Customers.TradingNameTooLong",
        $"The customer trading name must not exceed {length} characters.");

    public static Error InvalidTradingName => Error.Validation(
        "Customers.InvalidTradingName",
        "A customer with a CPF cannot have a trading name.");
    
    public static Error NotActive => Error.Validation(
        "Customers.NotActive",
        "The customer is not active.");
    
    public static Error AlreadyInactive => Error.Conflict(
        "Customers.AlreadyInactive",
        "The customer is already inactive.");
    
    public static Error AlreadyRegistered => Error.Conflict(
        "Customers.AlreadyRegistered",
        "There is a customer registered with the provided document.");
}