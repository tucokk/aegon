using Aegon.Modules.Accounts.Domain.Accounts;

namespace Aegon.Modules.Accounts.Application.Accounts.OpenAccount;

public sealed record OpenAccountCommandResponse(
    Guid Id,
    Guid CustomerId,
    string Agency,
    AccountNumberResponse AccountNumber,
    string Type,
    DateTime OpenedAtUtc)
{
    public static OpenAccountCommandResponse From(Account account)
    {
        return new OpenAccountCommandResponse(
            account.Id,
            account.CustomerId,
            account.Agency.Value,
            AccountNumberResponse.From(account.AccountNumber),
            account.Type.ToString(),
            account.OpenedAtUtc);
    }
}

