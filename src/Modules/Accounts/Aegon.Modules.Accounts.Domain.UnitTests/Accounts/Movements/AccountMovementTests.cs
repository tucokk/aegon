using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Domain.Accounts.Movements.Events;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts.Movements;

public sealed class AccountMovementTests
{
    #region Credit

    [Fact]
    public void Credit_Should_IncreaseBalanceAndCreateMovement_WhenAccountIsActive()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        Result result = account.Credit(AccountFixtures.Brl(100m), AccountFixtures.Ref("credit-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(100m));
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);

        AccountMovement movement = account.Movements.Single();
        movement.Id.ShouldNotBe(Guid.Empty);
        movement.AccountId.ShouldBe(account.Id);
        movement.Type.ShouldBe(AccountMovementType.Credit);
        movement.Amount.ShouldBe(AccountFixtures.Brl(100m));
        movement.BalanceAfter.ShouldBe(AccountFixtures.Brl(100m));
        movement.ReconciliationIdentifier.ShouldBe(AccountFixtures.Ref("credit-1"));
        movement.OccurredAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void Credit_Should_RaiseAccountMovementCreatedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        account.Credit(AccountFixtures.Brl(10m), AccountFixtures.Ref(), AccountFixtures.Now);

        // Assert
        AccountMovement movement = account.Movements.Single();
        AccountMovementCreatedDomainEvent domainEvent =
            movement.DomainEvents.OfType<AccountMovementCreatedDomainEvent>().Single();
        domainEvent.AccountMovementId.ShouldBe(movement.Id);
    }

    [Fact]
    public void Credit_Should_AccumulateBalanceAndChainBalanceAfter_WhenCalledMultipleTimes()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        account.Credit(AccountFixtures.Brl(100m), AccountFixtures.Ref("c1"), AccountFixtures.Now);
        account.Credit(AccountFixtures.Brl(50.25m), AccountFixtures.Ref("c2"), AccountFixtures.Now);
        account.Debit(AccountFixtures.Brl(30m), AccountFixtures.Ref("d1"), AccountFixtures.Now);

        // Assert
        account.Balance.ShouldBe(AccountFixtures.Brl(120.25m));
        account.Movements.Select(m => m.BalanceAfter.Amount).ShouldBe([100m, 150.25m, 120.25m]);
        account.Movements.Select(m => m.Type).ShouldBe(
            [AccountMovementType.Credit, AccountMovementType.Credit, AccountMovementType.Debit]);
    }

    [Fact]
    public void Credit_Should_ReturnNonPositiveAmount_WhenAmountIsZero()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        DateTime? updatedBefore = account.UpdatedAtUtc;

        // Act
        Result result = account.Credit(Money.Zero(Currency.Brl), AccountFixtures.Ref("zero"), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountMovementErrors.NonPositiveAmount);
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.Movements.Count.ShouldBe(1);
        account.UpdatedAtUtc.ShouldBe(updatedBefore);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.Blocked)]
    public void Credit_Should_ReturnBlocked_WhenAccountIsAwaitingBlockOrBlocked(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.Credit(AccountFixtures.Brl(10m), AccountFixtures.Ref(), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.Blocked);
        account.Balance.ShouldBe(Money.Zero(Currency.Brl));
        account.Movements.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void Credit_Should_ReturnClosed_WhenAccountIsAwaitingClosingOrClosed(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.Credit(AccountFixtures.Brl(10m), AccountFixtures.Ref(), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.Closed);
        account.Balance.ShouldBe(Money.Zero(Currency.Brl));
        account.Movements.ShouldBeEmpty();
    }

    #endregion

    #region Debit

    [Fact]
    public void Debit_Should_DecreaseBalanceAndCreateMovement_WhenBalanceIsEnough()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(30m), AccountFixtures.Ref("debit-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.Brl(70m));
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);

        AccountMovement movement = account.Movements.Last();
        movement.Type.ShouldBe(AccountMovementType.Debit);
        movement.Amount.ShouldBe(AccountFixtures.Brl(30m));
        movement.BalanceAfter.ShouldBe(AccountFixtures.Brl(70m));
        movement.ReconciliationIdentifier.ShouldBe(AccountFixtures.Ref("debit-1"));
        movement.OccurredAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void Debit_Should_ZeroTheBalance_WhenAmountEqualsBalance()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(100m), AccountFixtures.Ref("all"), AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(Money.Zero(Currency.Brl));
    }

    [Fact]
    public void Debit_Should_ReturnInsufficientBalance_WhenAmountExceedsBalance()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(100.01m), AccountFixtures.Ref("big"), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InsufficientBalance);
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.Movements.Count.ShouldBe(1);
    }

    [Fact]
    public void Debit_Should_ReturnInsufficientBalance_WhenAccountHasNoBalance()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        Result result = account.Debit(AccountFixtures.Brl(0.01m), AccountFixtures.Ref(), AccountFixtures.Now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InsufficientBalance);
        account.Movements.ShouldBeEmpty();
    }

    [Fact]
    public void Debit_Should_ReturnInsufficientBalance_WhenAmountExceedsAvailableButNotBalance()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 70m);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(40m), AccountFixtures.Ref("debit"), AccountFixtures.Now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InsufficientBalance);
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
    }

    [Fact]
    public void Debit_Should_Succeed_WhenAmountEqualsAvailable()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 70m);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(30m), AccountFixtures.Ref("debit"), AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.Brl(70m));
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(70m));
        account.AvailableBalance.ShouldBe(Money.Zero(Currency.Brl));
    }

    [Fact]
    public void Debit_Should_ReturnNonPositiveAmount_WhenAmountIsZero()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.Debit(Money.Zero(Currency.Brl), AccountFixtures.Ref("zero"), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountMovementErrors.NonPositiveAmount);
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.Movements.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.Blocked)]
    public void Debit_Should_ReturnBlocked_WhenAccountIsAwaitingBlockOrBlocked(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(10m), AccountFixtures.Ref(), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.Blocked);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void Debit_Should_ReturnClosed_WhenAccountIsAwaitingClosingOrClosed(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.Debit(AccountFixtures.Brl(10m), AccountFixtures.Ref(), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.Closed);
    }

    [Fact]
    public void Debit_Should_ReturnBlocked_BeforeCheckingBalance_WhenAccountIsBlocked()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.Blocked);

        // Act: balance is zero, so the amount would also be insufficient
        Result result = account.Debit(AccountFixtures.Brl(10m), AccountFixtures.Ref(), AccountFixtures.Now);

        // Assert
        result.Error.ShouldBe(AccountErrors.Blocked);
    }

    #endregion

    #region Invariant

    [Fact]
    public void Balance_Should_EqualSumOfCreditsMinusDebits_AfterManyOperations()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        account.Credit(AccountFixtures.Brl(500m), AccountFixtures.Ref("c1"), AccountFixtures.Now);
        account.Debit(AccountFixtures.Brl(120.40m), AccountFixtures.Ref("d1"), AccountFixtures.Now);
        account.Credit(AccountFixtures.Brl(0.01m), AccountFixtures.Ref("c2"), AccountFixtures.Now);
        account.Debit(AccountFixtures.Brl(79.61m), AccountFixtures.Ref("d2"), AccountFixtures.Now);
        account.Debit(AccountFixtures.Brl(1000m), AccountFixtures.Ref("rejected"), AccountFixtures.Now);

        // Assert
        decimal credits = account.Movements.Where(m => m.Type == AccountMovementType.Credit).Sum(m => m.Amount.Amount);
        decimal debits = account.Movements.Where(m => m.Type == AccountMovementType.Debit).Sum(m => m.Amount.Amount);
        account.Balance.Amount.ShouldBe(credits - debits);
        account.Balance.ShouldBe(AccountFixtures.Brl(300m));
        account.Movements.Count.ShouldBe(4);
    }

    #endregion
}
