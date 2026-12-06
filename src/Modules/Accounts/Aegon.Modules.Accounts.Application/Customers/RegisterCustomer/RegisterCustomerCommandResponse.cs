using Aegon.Modules.Accounts.Domain.Customers;

namespace Aegon.Modules.Accounts.Application.Customers.RegisterCustomer;

public sealed record RegisterCustomerCommandResponse(
    Guid Id,
    string Name,
    string? TradingName,
    string Document,
    string DocumentType,
    string Status,
    DateTime CreatedAtUtc)
{
    public static RegisterCustomerCommandResponse From(Customer customer)
    {
        return new RegisterCustomerCommandResponse(
            customer.Id, 
            customer.Name, 
            customer.TradingName, 
            customer.Document.Value, 
            customer.Document.Type.ToString(), 
            customer.Status.ToString(), 
            customer.CreatedAtUtc);
    }
}