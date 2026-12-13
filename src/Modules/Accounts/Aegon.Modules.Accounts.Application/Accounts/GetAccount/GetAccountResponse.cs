using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;

namespace Aegon.Modules.Accounts.Application.Accounts.GetAccount;

public sealed record GetAccountResponse(
    Guid AccountId,
    string CustomerName,
    string? TradeName,
    string Document,
    string Agency,
    string AccountNumber,
    string Type,
    string Status,
    decimal Balance,
    decimal AvailableBalance)
{
    public static GetAccountResponse From(Account account, Customer customer)
    {
        return new GetAccountResponse(
            account.Id,
            customer.Name,
            customer.TradeName,
            customer.Document.Value,
            account.Agency.Value,
            account.Number.ToString(),
            account.Type.ToString(),
            account.Status.ToString(),
            account.Balance.Amount,
            account.AvailableBalance.Amount);
    }
}