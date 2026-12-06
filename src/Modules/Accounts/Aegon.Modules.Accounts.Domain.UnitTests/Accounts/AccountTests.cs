using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Events;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts;

public sealed class AccountTests
{
    #region Open

    [Fact]
    public void Open_Should_ReturnActiveAccountWithZeroBalance_WhenCustomerIsActive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        DateTime openedAtUtc = new(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Result<Account> result = Account.Open(customer, AccountFixtures.Number(42), openedAtUtc);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        Account account = result.Value;
        account.Id.ShouldNotBe(Guid.Empty);
        account.CustomerId.ShouldBe(customer.Id);
        account.Agency.ShouldBe(Agency.Default);
        account.AccountNumber.ShouldBe(AccountFixtures.Number(42));
        account.Type.ShouldBe(AccountType.Payment);
        account.Status.ShouldBe(AccountStatus.Active);
        account.OpenedAtUtc.ShouldBe(openedAtUtc);
        account.UpdatedAtUtc.ShouldBeNull();
        account.Balance.ShouldBe(Money.Zero(Currency.Brl));
        account.ReservedBalance.ShouldBe(Money.Zero(Currency.Brl));
        account.AvailableBalance.ShouldBe(Money.Zero(Currency.Brl));
        account.Movements.ShouldBeEmpty();
        account.Reservations.ShouldBeEmpty();
    }

    [Fact]
    public void Open_Should_RaiseAccountOpenedDomainEvent_WhenCustomerIsActive()
    {
        // Act
        Account account = AccountFixtures.Open();

        // Assert
        account.DomainEvents.Count.ShouldBe(1);
        AccountOpenedDomainEvent domainEvent = account.DomainEvents.OfType<AccountOpenedDomainEvent>().Single();
        domainEvent.AccountId.ShouldBe(account.Id);
    }

    [Fact]
    public void Open_Should_GenerateDifferentIds_WhenCalledMultipleTimes()
    {
        // Act
        Account first = AccountFixtures.Open();
        Account second = AccountFixtures.Open();

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void Open_Should_ReturnNotActive_WhenCustomerIsInactive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);

        // Act
        Result<Account> result = Account.Open(customer, AccountFixtures.Number(), AccountFixtures.Now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotActive);
    }

    [Fact]
    public void Open_Should_ReturnSuccess_WhenCustomerWasReactivated()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);
        customer.Reactivate(CustomerFixtures.DefaultUtcNow);

        // Act
        Result<Account> result = Account.Open(customer, AccountFixtures.Number(), AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Open_Should_ReturnSuccess_WhenCustomerIsBusiness()
    {
        // Act
        Result<Account> result = Account.Open(
            CustomerFixtures.CreateBusiness(), AccountFixtures.Number(), AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    #endregion

    #region RequestBlock

    [Fact]
    public void RequestBlock_Should_MoveToAwaitingBlock_WhenAccountIsActive()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        Result result = account.RequestBlock(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.AwaitingBlock);
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.Blocked)]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void RequestBlock_Should_ReturnInvalidStatusTransition_WhenAccountIsNotActive(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.RequestBlock(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InvalidStatusTransition);
        account.Status.ShouldBe(status);
    }

    #endregion

    #region CompleteBlock

    [Fact]
    public void CompleteBlock_Should_MoveToBlocked_WhenAwaitingBlockAndNothingIsOpen()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.AwaitingBlock);

        // Act
        Result result = account.CompleteBlock(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Blocked);
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void CompleteBlock_Should_ReturnHasOpenReservations_WhenThereIsAnOpenReservation()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);
        account.RequestBlock(AccountFixtures.Now);

        // Act
        Result result = account.CompleteBlock(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.HasOpenReservations);
        account.Status.ShouldBe(AccountStatus.AwaitingBlock);
    }

    [Fact]
    public void CompleteBlock_Should_Succeed_WhenReservationWasReleased()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);
        account.RequestBlock(AccountFixtures.Now);
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.CompleteBlock(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Blocked);
    }

    [Fact]
    public void CompleteBlock_Should_Succeed_WhenReservationWasConfirmed()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);
        account.RequestBlock(AccountFixtures.Now);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.CompleteBlock(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Blocked);
    }

    [Fact]
    public void CompleteBlock_Should_Succeed_WhenAccountHasBalanceAndNoOpenItems()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        account.RequestBlock(AccountFixtures.Now);

        // Act
        Result result = account.CompleteBlock(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
    }

    [Theory]
    [InlineData(AccountStatus.Active)]
    [InlineData(AccountStatus.Blocked)]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void CompleteBlock_Should_ReturnInvalidStatusTransition_WhenAccountIsNotAwaitingBlock(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.CompleteBlock(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InvalidStatusTransition);
        account.Status.ShouldBe(status);
    }

    #endregion

    #region Unblock

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.Blocked)]
    public void Unblock_Should_MoveToActive_WhenAccountIsAwaitingBlockOrBlocked(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.Unblock(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Active);
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Theory]
    [InlineData(AccountStatus.Active)]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void Unblock_Should_ReturnInvalidStatusTransition_WhenAccountIsNotBlocking(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.Unblock(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InvalidStatusTransition);
        account.Status.ShouldBe(status);
    }

    [Fact]
    public void Unblock_Should_KeepOpenReservations_WhenAccountReturnsToActive()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);
        account.RequestBlock(AccountFixtures.Now);

        // Act
        account.Unblock(AccountFixtures.Later);

        // Assert
        account.Status.ShouldBe(AccountStatus.Active);
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(40m));
    }

    #endregion

    #region RequestClosing

    [Theory]
    [InlineData(AccountStatus.Active)]
    [InlineData(AccountStatus.Blocked)]
    public void RequestClosing_Should_MoveToAwaitingClosing_WhenAccountIsActiveOrBlocked(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.RequestClosing(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.AwaitingClosing);
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void RequestClosing_Should_ReturnInvalidStatusTransition_WhenStatusDoesNotAllowIt(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.RequestClosing(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InvalidStatusTransition);
        account.Status.ShouldBe(status);
    }

    #endregion

    #region CompleteClosing

    [Fact]
    public void CompleteClosing_Should_MoveToClosed_WhenAwaitingClosingAndBalanceIsZero()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.AwaitingClosing);

        // Act
        Result result = account.CompleteClosing(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Closed);
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void CompleteClosing_Should_ReturnHasBalance_WhenBalanceIsNotZero()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(0.01m);
        account.RequestClosing(AccountFixtures.Now);

        // Act
        Result result = account.CompleteClosing(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.HasBalance);
        account.Status.ShouldBe(AccountStatus.AwaitingClosing);
    }

    [Fact]
    public void CompleteClosing_Should_Succeed_WhenBalanceWasEmptiedByDebit()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        account.Debit(AccountFixtures.Brl(100m), AccountFixtures.Ref("withdraw"), AccountFixtures.Now);
        account.RequestClosing(AccountFixtures.Now);

        // Act
        Result result = account.CompleteClosing(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Closed);
    }

    [Fact]
    public void CompleteClosing_Should_Succeed_WhenBalanceWasEmptiedByConfirmedReservation()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 100m);
        account.RequestClosing(AccountFixtures.Now);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.CompleteClosing(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(AccountStatus.Closed);
    }

    [Theory]
    [InlineData(AccountStatus.Active)]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.Blocked)]
    [InlineData(AccountStatus.Closed)]
    public void CompleteClosing_Should_ReturnInvalidStatusTransition_WhenAccountIsNotAwaitingClosing(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result result = account.CompleteClosing(AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InvalidStatusTransition);
        account.Status.ShouldBe(status);
    }

    #endregion

    #region Domain events

    [Fact]
    public void RequestBlock_Should_RaiseAccountBlockRequestedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.Open();
        account.ClearDomainEvents();

        // Act
        account.RequestBlock(AccountFixtures.Later);

        // Assert
        account.DomainEvents.OfType<AccountBlockRequestedDomainEvent>().Single().AccountId.ShouldBe(account.Id);
        account.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void CompleteBlock_Should_RaiseAccountBlockedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.AwaitingBlock);
        account.ClearDomainEvents();

        // Act
        account.CompleteBlock(AccountFixtures.Later);

        // Assert
        account.DomainEvents.OfType<AccountBlockedDomainEvent>().Single().AccountId.ShouldBe(account.Id);
        account.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void Unblock_Should_RaiseAccountUnblockedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.Blocked);
        account.ClearDomainEvents();

        // Act
        account.Unblock(AccountFixtures.Later);

        // Assert
        account.DomainEvents.OfType<AccountUnblockedDomainEvent>().Single().AccountId.ShouldBe(account.Id);
        account.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void RequestClosing_Should_RaiseAccountClosingRequestedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.Open();
        account.ClearDomainEvents();

        // Act
        account.RequestClosing(AccountFixtures.Later);

        // Assert
        account.DomainEvents.OfType<AccountClosingRequestedDomainEvent>().Single().AccountId.ShouldBe(account.Id);
        account.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void CompleteClosing_Should_RaiseAccountClosedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.AwaitingClosing);
        account.ClearDomainEvents();

        // Act
        account.CompleteClosing(AccountFixtures.Later);

        // Assert
        account.DomainEvents.OfType<AccountClosedDomainEvent>().Single().AccountId.ShouldBe(account.Id);
        account.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void StatusChanges_Should_NotRaiseEvents_WhenTransitionFails()
    {
        // Arrange
        Account account = AccountFixtures.Open();
        account.ClearDomainEvents();

        // Act
        account.CompleteBlock(AccountFixtures.Later);
        account.Unblock(AccountFixtures.Later);
        account.CompleteClosing(AccountFixtures.Later);

        // Assert
        account.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void CompleteBlock_Should_NotRaiseEvent_WhenThereIsAnOpenReservation()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 10m);
        account.RequestBlock(AccountFixtures.Now);
        account.ClearDomainEvents();

        // Act
        account.CompleteBlock(AccountFixtures.Later);

        // Assert
        account.DomainEvents.ShouldBeEmpty();
    }

    #endregion

    #region Closed account is final

    [Fact]
    public void ClosedAccount_Should_RejectEveryStatusTransition()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.Closed);

        // Act
        Result[] results =
        [
            account.RequestBlock(AccountFixtures.Later),
            account.CompleteBlock(AccountFixtures.Later),
            account.Unblock(AccountFixtures.Later),
            account.RequestClosing(AccountFixtures.Later),
            account.CompleteClosing(AccountFixtures.Later)
        ];

        // Assert
        results.ShouldAllBe(r => r.IsFailure && r.Error == AccountErrors.InvalidStatusTransition);
        account.Status.ShouldBe(AccountStatus.Closed);
    }

    #endregion
}
