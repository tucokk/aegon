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

    #region Block

    [Fact]
    public void Block_Should_ChangeTheStatusToBlocked_AndRegisterWhenItHappened()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var utcNow = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Result result = account.Block(utcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Blocked);
        account.UpdatedAtUtc.ShouldBe(utcNow);
    }

    [Fact]
    public void Block_Should_KeepTheBalanceAndTheAvailableBalance()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Credit("CARGA-0001", AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);

        // Act
        account.Block(AccountFixtures.DefaultUtcNow);

        // Assert
        account.Balance.ShouldBe(AccountFixtures.CreateMoney(500.00m));
        account.AvailableBalance.ShouldBe(AccountFixtures.CreateMoney(500.00m));
    }

    [Fact]
    public void Block_Should_ReturnAlreadyBlockedError_WhenTheAccountIsAlreadyBlocked()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var firstBlockUtc = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);
        account.Block(firstBlockUtc);

        // Act
        Result result = account.Block(firstBlockUtc.AddHours(1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.AlreadyBlocked");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        account.Status.ShouldBe(AccountStatus.Blocked);
        account.UpdatedAtUtc.ShouldBe(firstBlockUtc);
    }

    #endregion

    #region Unblock

    [Fact]
    public void Unblock_Should_ChangeTheStatusToActive_AndRegisterWhenItHappened()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Block(AccountFixtures.DefaultUtcNow);
        var utcNow = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Result result = account.Unblock(utcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Active);
        account.UpdatedAtUtc.ShouldBe(utcNow);
    }

    [Fact]
    public void Unblock_Should_ReturnNotBlockedError_WhenTheAccountIsActive()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();

        // Act
        Result result = account.Unblock(AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotBlocked");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        account.Status.ShouldBe(AccountStatus.Active);
        account.UpdatedAtUtc.ShouldBeNull();
    }

    #endregion

    #region Close

    [Fact]
    public void Close_Should_ChangeTheStatusToClosed_AndRegisterWhenItHappened()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var utcNow = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Result result = account.Close(utcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Closed);
        account.UpdatedAtUtc.ShouldBe(utcNow);
        account.Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Close_Should_Succeed_WhenTheAccountIsBlockedAndHasNoBalance()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Block(AccountFixtures.DefaultUtcNow);

        // Act
        Result result = account.Close(AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Closed);
    }

    [Fact]
    public void Close_Should_ReturnHasBalanceError_WhenTheAccountHasTheSmallestBalance()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Credit(Identifier, AccountFixtures.CreateMoney(0.01m), AccountFixtures.DefaultUtcNow);

        // Act
        Result result = account.Close(AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.HasBalance");
        result.Error.Type.ShouldBe(ErrorType.Unprocessable);
        account.Status.ShouldBe(AccountStatus.Active);
        account.UpdatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void Close_Should_ReturnHasBalanceError_WhenTheAccountIsBlockedWithBalance()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Credit(Identifier, AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);
        account.Block(AccountFixtures.DefaultUtcNow);

        // Act
        Result result = account.Close(AccountFixtures.DefaultUtcNow);

        // Assert
        result.Error.Code.ShouldBe("Accounts.HasBalance");
        account.Status.ShouldBe(AccountStatus.Blocked);
    }

    [Fact]
    public void Close_Should_ReturnAlreadyClosedError_WhenTheAccountIsAlreadyClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var firstCloseUtc = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);
        account.Close(firstCloseUtc);

        // Act
        Result result = account.Close(firstCloseUtc.AddHours(1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.AlreadyClosed");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        account.Status.ShouldBe(AccountStatus.Closed);
        account.UpdatedAtUtc.ShouldBe(firstCloseUtc);
    }

    #endregion

    #region ClosedAccount

    [Fact]
    public void Block_Should_ReturnAlreadyClosedError_WhenTheAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Close(AccountFixtures.DefaultUtcNow);

        // Act
        Result result = account.Block(AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.AlreadyClosed");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        account.Status.ShouldBe(AccountStatus.Closed);
    }

    [Fact]
    public void Unblock_Should_ReturnAlreadyClosedError_WhenTheAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Close(AccountFixtures.DefaultUtcNow);

        // Act
        Result result = account.Unblock(AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.AlreadyClosed");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        account.Status.ShouldBe(AccountStatus.Closed);
    }

    [Fact]
    public void Credit_Should_ReturnClosedError_AndKeepTheBalance_WhenTheAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Close(AccountFixtures.DefaultUtcNow);

        // Act
        Result<Movement> result = account.Credit("CARGA-0004", AccountFixtures.CreateMoney(100.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.Closed");
        result.Error.Type.ShouldBe(ErrorType.Unprocessable);
        account.Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public void Credit_Should_ReturnClosedError_BeforeValidatingTheInput_WhenTheAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Close(AccountFixtures.DefaultUtcNow);

        // Act
        Result<Movement> result = account.Credit("", Money.Zero, AccountFixtures.DefaultUtcNow);

        // Assert
        result.Error.Code.ShouldBe("Accounts.Closed");
    }

    [Fact]
    public void Block_Should_KeepWhenTheAccountWasClosed_WhenTheAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var closedAtUtc = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);
        account.Close(closedAtUtc);

        // Act
        account.Block(closedAtUtc.AddHours(1));

        // Assert
        account.UpdatedAtUtc.ShouldBe(closedAtUtc);
    }

    [Fact]
    public void Unblock_Should_KeepWhenTheAccountWasClosed_WhenTheAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        var closedAtUtc = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);
        account.Close(closedAtUtc);

        // Act
        account.Unblock(closedAtUtc.AddHours(1));

        // Assert
        account.UpdatedAtUtc.ShouldBe(closedAtUtc);
    }

    [Fact]
    public void Close_Should_RegisterWhenItHappened_WhenTheAccountWasBlocked()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Block(AccountFixtures.DefaultUtcNow);
        var closedAtUtc = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        account.Close(closedAtUtc);

        // Assert
        account.UpdatedAtUtc.ShouldBe(closedAtUtc);
    }

    [Fact]
    public void Credit_Should_ReturnClosedError_NotBlocked_WhenTheAccountWasBlockedAndThenClosed()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Block(AccountFixtures.DefaultUtcNow);
        account.Close(AccountFixtures.DefaultUtcNow);

        // Act
        Result<Movement> result = account.Credit("CARGA-0004", AccountFixtures.CreateMoney(100.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.Error.Code.ShouldBe("Accounts.Closed");
        account.Balance.ShouldBe(Money.Zero);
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

    [Fact]
    public void Credit_Should_ReturnBlockedError_AndKeepTheBalance_WhenTheAccountIsBlocked()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Credit("CARGA-0001", AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);
        account.Block(AccountFixtures.DefaultUtcNow);

        // Act
        Result<Movement> result = account.Credit("CARGA-0003", AccountFixtures.CreateMoney(100.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.Blocked");
        result.Error.Type.ShouldBe(ErrorType.Unprocessable);
        account.Balance.ShouldBe(AccountFixtures.CreateMoney(500.00m));
    }

    [Fact]
    public void Credit_Should_ReturnBlockedError_BeforeValidatingTheInput_WhenTheAccountIsBlocked()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Block(AccountFixtures.DefaultUtcNow);

        // Act
        Result<Movement> result = account.Credit("", Money.Zero, AccountFixtures.DefaultUtcNow);

        // Assert
        result.Error.Code.ShouldBe("Accounts.Blocked");
    }

    [Fact]
    public void Credit_Should_Succeed_WhenTheAccountIsUnblocked()
    {
        // Arrange
        Account account = AccountFixtures.CreateAccount();
        account.Credit("CARGA-0001", AccountFixtures.CreateMoney(500.00m), AccountFixtures.DefaultUtcNow);
        account.Block(AccountFixtures.DefaultUtcNow);
        account.Unblock(AccountFixtures.DefaultUtcNow);

        // Act
        Result<Movement> result = account.Credit("CARGA-0003", AccountFixtures.CreateMoney(100.00m), AccountFixtures.DefaultUtcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.CreateMoney(600.00m));
    }

    #endregion
}
