using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Movements;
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

    #region Credit

    private const string Identifier = "CARGA-0001";

    [Fact]
    public void Credit_Should_AddTheAmountToTheBalance()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        Result<Movement> result = account.Credit(Identifier, AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.CreateMoney(500.00m));
    }

    [Fact]
    public void Credit_Should_KeepTheAvailableBalanceEqualToTheBalance_WhenNothingIsReserved()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        account.Credit(Identifier, AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        account.AvailableBalance.ShouldBe(AccountFixtures.CreateMoney(500.00m));
    }

    [Fact]
    public void Credit_Should_ReturnACreditMovementWithTheInformedData()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var utcNow = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Movement movement = account.Credit(Identifier, AccountFixtures.CreateMoney(500.00m), utcNow).Value;

        // Assert
        movement.Id.ShouldNotBe(Guid.Empty);
        movement.AccountId.ShouldBe(account.Id);
        movement.Type.ShouldBe(MovementType.Credit);
        movement.Identifier.ShouldBe(Identifier);
        movement.Amount.ShouldBe(AccountFixtures.CreateMoney(500.00m));
        movement.BalanceAfter.ShouldBe(AccountFixtures.CreateMoney(500.00m));
        movement.OccurredAtUtc.ShouldBe(utcNow);
    }

    [Fact]
    public void Credit_Should_AccumulateTheBalance_WhenCreditedTwice()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        Movement first = account.Credit("CARGA-0001", AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow).Value;
        Movement second = account.Credit("CARGA-0002", AccountFixtures.CreateMoney(200.00m), AccountFixtures.DefaultUtcNow).Value;

        // Assert
        first.BalanceAfter.ShouldBe(AccountFixtures.CreateMoney(500.00m));
        second.BalanceAfter.ShouldBe(AccountFixtures.CreateMoney(700.00m));
        account.Balance.ShouldBe(AccountFixtures.CreateMoney(700.00m));
    }

    [Fact]
    public void Credit_Should_GenerateDifferentMovementIds()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        Movement first = account.Credit("CARGA-0001", AccountFixtures.CreateMoney(1.00m), AccountFixtures.DefaultUtcNow).Value;
        Movement second = account.Credit("CARGA-0002", AccountFixtures.CreateMoney(1.00m), AccountFixtures.DefaultUtcNow).Value;

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void Credit_Should_ReturnMustBePositiveError_WhenAmountIsZero()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        Result<Movement> result = account.Credit(Identifier, Money.Zero, AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Money.MustBePositive");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        account.Balance.ShouldBe(Money.Zero);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Credit_Should_ReturnIdentifierRequiredError_WhenIdentifierIsEmpty(string identifier)
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        Result<Movement> result = account.Credit(identifier, AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Movements.IdentifierRequired");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        account.Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Credit_Should_ReturnIdentifierTooLongError_WhenIdentifierExceedsTheLimit()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        string identifier = new('i', Movement.MaxIdentifierLength + 1);

        // Act
        Result<Movement> result = account.Credit(identifier, AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Movements.IdentifierTooLong");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        account.Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Credit_Should_Succeed_WhenIdentifierHasExactlyTheMaximumLength()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        string identifier = new('i', Movement.MaxIdentifierLength);

        // Act
        Result<Movement> result = account.Credit(identifier, AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    #endregion
}
