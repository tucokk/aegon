using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;

internal static class AccountFixtures
{
    internal static readonly DateTime Now = CustomerFixtures.DefaultUtcNow;
    internal static readonly DateTime Later = Now.AddHours(1);
    internal static readonly DateTime Expiration = Now.AddDays(1);

    internal static Money Brl(decimal amount) =>
        Money.Create(amount, Currency.Brl).Value;

    internal static ReconciliationIdentifier Ref(string value = "ref-1") =>
        ReconciliationIdentifier.Create(value).Value;

    internal static AccountNumber Number(long sequence = 1) =>
        AccountNumber.Create(sequence).Value;

    internal static Account Open(Customer? customer = null) =>
        Account.Open(customer ?? CustomerFixtures.CreatePerson(), Number(), Now).Value;

    internal static Account OpenWithBalance(decimal balance)
    {
        Account account = Open();

        if (balance > 0)
        {
            account.Credit(Brl(balance), Ref("seed"), Now).IsSuccess.ShouldBeTrue();
        }

        return account;
    }

    internal static Account InStatus(AccountStatus status)
    {
        Account account = Open();

        switch (status)
        {
            case AccountStatus.Active:
                break;
            case AccountStatus.AwaitingBlock:
                account.RequestBlock(Now);
                break;
            case AccountStatus.Blocked:
                account.RequestBlock(Now);
                account.CompleteBlock(Now);
                break;
            case AccountStatus.AwaitingClosing:
                account.RequestClosing(Now);
                break;
            case AccountStatus.Closed:
                account.RequestClosing(Now);
                account.CompleteClosing(Now);
                break;
        }

        account.Status.ShouldBe(status);

        return account;
    }

    internal static Reservation Reserve(Account account, decimal amount, string reference = "res-1", DateTime? expiresAtUtc = null) =>
        account.Reserve(Ref(reference), Brl(amount), expiresAtUtc ?? Expiration, Now).Value;
}
