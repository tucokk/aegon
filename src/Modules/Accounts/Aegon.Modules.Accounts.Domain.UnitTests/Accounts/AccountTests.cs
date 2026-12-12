using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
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

    #region Balance

    [Fact]
    public void Open_Should_StartWithZeroBalance()
    {
        // Act
        Account account = AccountFixtures.CreateAccount();

        // Assert
        account.Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Open_Should_StartWithZeroReservedAmount()
    {
        // Act
        Account account = AccountFixtures.CreateAccount();

        // Assert
        account.ReservedAmount.ShouldBe(Money.Zero);
    }

    [Fact]
    public void AvailableBalance_Should_BeZero_WhenAccountIsJustOpened()
    {
        // Act
        Account account = AccountFixtures.CreateAccount();

        // Assert
        account.AvailableBalance.ShouldBe(Money.Zero);
    }

    [Fact]
    public void AvailableBalance_Should_BeTheBalanceMinusTheReservedAmount()
    {
        // Act
        Account account = AccountFixtures.CreateAccount();

        // Assert
        // Balance and reserved amount only change through the operations of KAN-150 and F2, so there is no way to
        // build a non-zero case yet. Add the case with values (e.g. 100.00 and 30.50) when those operations exist.
        account.AvailableBalance.ShouldBe(account.Balance - account.ReservedAmount);
    }

    #endregion
}
