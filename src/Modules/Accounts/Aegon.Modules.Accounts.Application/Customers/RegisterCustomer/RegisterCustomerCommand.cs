using Aegon.Common.Application.Messaging;

namespace Aegon.Modules.Accounts.Application.Customers.RegisterCustomer;

public sealed record RegisterCustomerCommand(
    string Name,
    string? TradingName,
    string Document,
    AddressRequest Address) : ICommand<RegisterCustomerCommandResponse>;

public sealed record AddressRequest(
    string PostalCode, 
    string State, 
    string City, 
    string Street);