namespace Aegon.Modules.Accounts.Domain.Customers;

public sealed record Address(
    string PostalCode, 
    string State, 
    string City, 
    string Street);