using Aegon.Modules.Accounts.Domain.Accounts;

namespace Aegon.Modules.Accounts.Application.Accounts;

public sealed record AccountNumberResponse(string Sequence, int Digit)
{
    public static AccountNumberResponse From(AccountNumber accountNumber) =>
        new(accountNumber.Sequence, accountNumber.Digit);
}