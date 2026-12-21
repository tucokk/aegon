using Aegon.Modules.Bacen.Domain.PiAccounts;

namespace Aegon.Modules.Bacen.Features.PiAccounts;

internal sealed record PiAccountResponse(
    string Ispb,
    decimal Balance,
    decimal BlockedAmount,
    decimal AvailableBalance,
    string Status)
{
    public static PiAccountResponse From(PiAccount account) =>
        new(account.Ispb.Value, account.Balance, account.BlockedAmount, account.AvailableBalance, account.Status.ToString());
}
