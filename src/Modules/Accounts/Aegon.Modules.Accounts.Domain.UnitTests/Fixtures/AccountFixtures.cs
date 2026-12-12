using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;

internal static class AccountFixtures
{
    internal static Money CreateMoney(decimal amount) => Money.Create(amount).Value;

    internal static readonly DateTime DefaultUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    internal static AccountNumber CreateAccountNumber(long number = 1) => AccountNumber.Create(number).Value;

    internal static Account CreateAccount(
        Guid? customerId = null,
        AccountNumber? number = null,
        DateTime? utcNow = null) => Account.Open(
            customerId ?? Guid.NewGuid(),
            number ?? CreateAccountNumber(),
            utcNow ?? DefaultUtcNow);
}
