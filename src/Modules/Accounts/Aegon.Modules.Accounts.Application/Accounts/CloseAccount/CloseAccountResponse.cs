using Aegon.Modules.Accounts.Domain.Accounts;

namespace Aegon.Modules.Accounts.Application.Accounts.CloseAccount;

public sealed record CloseAccountResponse(
    Guid AccountId,
    string Status,
    DateTime? UpdatedAtUtc)
{
    public static CloseAccountResponse From(Account account)
    {
        return new(account.Id, account.Status.ToString(), account.UpdatedAtUtc);
    }
}