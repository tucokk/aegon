using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers;

public static class CustomerErrors
{
    public static Error NameRequired => Error.Validation(
        "Customers.NameRequired",
        "The name must be informed.");
    
    public static Error NameTooLong(int length) => Error.Validation(
        "Customers.NameTooLong",
        $"The name cannot exceeds {length} characters.");
    
    public static Error TradeNameNotAllowed => Error.Validation(
        "Customers.TradeNameNotAllowed",
        "A trade name is not allowed for an individual.");

    public static Error DocumentAlreadyRegistered(string document) => Error.Conflict(
        "Customers.DocumentAlreadyRegistered",
        $"The document {document} is already registered.");
}