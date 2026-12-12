using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts;

public sealed class AccountTests
{
    #region Open

    [Fact]
    public void Open_Should_KeepTheInformedData()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        AccountNumber number = AccountFixtures.CreateAccountNumber(2);
        var utcNow = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Account account = Account.Open(customerId, number, utcNow);

        // Assert
        account.Id.ShouldNotBe(Guid.Empty);
        account.CustomerId.ShouldBe(customerId);
        account.Number.ShouldBe(number);
        account.OpenedAtUtc.ShouldBe(utcNow);
    }

    [Fact]
    public void Open_Should_OpenAnActivePaymentAccountInTheDefaultAgency()
    {
        // Act
        Account account = AccountFixtures.CreateAccount();

        // Assert
        account.Agency.ShouldBe(Agency.Default);
        account.Type.ShouldBe(AccountType.Payment);
        account.Status.ShouldBe(AccountStatus.Active);
    }

    [Fact]
    public void Open_Should_GenerateDifferentIds_WhenCalledMultipleTimes()
    {
        // Act
        Account first = AccountFixtures.CreateAccount();
        Account second = AccountFixtures.CreateAccount();

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    #endregion
}
