using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

public sealed record OpenAccountResponse(
    Guid AccountId,
    Guid CustomerId,
    string CustomerName,
    string? TradeName,
    string Document,
    string Agency,
    string AccountNumber,
    string Type,
    string Status)
{
    public static OpenAccountResponse From(Account account, Customer customer)
    {
        return new OpenAccountResponse(
            account.Id,
            customer.Id,
            customer.Name,
            customer.TradeName,
            customer.Document.Value,
            account.Agency.Value,
            account.Number.ToString(),
            account.Type.ToString(),
            account.Status.ToString());
    }
}