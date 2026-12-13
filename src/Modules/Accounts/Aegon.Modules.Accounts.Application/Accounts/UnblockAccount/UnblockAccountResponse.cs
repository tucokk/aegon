using Aegon.Modules.Accounts.Domain.Accounts;

namespace Aegon.Modules.Accounts.Application.Accounts.UnblockAccount;

public sealed record UnblockAccountResponse(
    Guid AccountId,
    string Status,
    DateTime? UpdatedAtUtc)
{
    public static UnblockAccountResponse From(Account account)
    {
        return new(account.Id, account.Status.ToString(), account.UpdatedAtUtc);
    }
}