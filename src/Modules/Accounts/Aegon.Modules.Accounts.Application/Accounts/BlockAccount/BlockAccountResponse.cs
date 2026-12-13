using Aegon.Modules.Accounts.Domain.Accounts;

namespace Aegon.Modules.Accounts.Application.Accounts.BlockAccount;

public sealed record BlockAccountResponse(
    Guid AccountId,
    string Status,
    DateTime? UpdatedAtUtc)
{
    public static BlockAccountResponse From(Account account)
    {
        return new(account.Id, account.Status.ToString(), account.UpdatedAtUtc);
    }
}