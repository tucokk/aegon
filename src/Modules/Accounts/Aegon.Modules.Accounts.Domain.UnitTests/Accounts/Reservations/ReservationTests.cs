using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations.Events;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Accounts.Reservations;

public sealed class ReservationTests
{
    private static readonly Money Zero = Money.Zero(Currency.Brl);

    #region Reserve

    [Fact]
    public void Reserve_Should_CreateOpenReservation_WhenAmountIsWithinAvailable()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-1"), AccountFixtures.Brl(40m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        Reservation reservation = result.Value;
        reservation.Id.ShouldNotBe(Guid.Empty);
        reservation.AccountId.ShouldBe(account.Id);
        reservation.ReconciliationIdentifier.ShouldBe(AccountFixtures.Ref("res-1"));
        reservation.Amount.ShouldBe(AccountFixtures.Brl(40m));
        reservation.Status.ShouldBe(ReservationStatus.Open);
        reservation.CreatedAtUtc.ShouldBe(AccountFixtures.Later);
        reservation.ExpiresAtUtc.ShouldBe(AccountFixtures.Expiration);
        reservation.ResolvedAtUtc.ShouldBeNull();
        reservation.UpdatedAtUtc.ShouldBeNull();
        account.Reservations.Single().ShouldBeSameAs(reservation);
    }

    [Fact]
    public void Reserve_Should_IncreaseReservedAndKeepBalance_WhenReservationIsCreated()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        AccountFixtures.Reserve(account, 40m);

        // Assert
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(40m));
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(60m));
        account.Movements.Count.ShouldBe(1);
    }

    [Fact]
    public void Reserve_Should_TouchAccountUpdatedAt_ToTriggerConcurrencyCheck()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        account.Reserve(AccountFixtures.Ref(), AccountFixtures.Brl(10m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void Reserve_Should_RaiseReservationCreatedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Reservation reservation = AccountFixtures.Reserve(account, 10m);

        // Assert
        ReservationCreatedDomainEvent domainEvent =
            reservation.DomainEvents.OfType<ReservationCreatedDomainEvent>().Single();
        domainEvent.ReservationId.ShouldBe(reservation.Id);
    }

    [Fact]
    public void Reserve_Should_Succeed_WhenAmountEqualsAvailable()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), AccountFixtures.Brl(100m), AccountFixtures.Expiration, AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.AvailableBalance.ShouldBe(Zero);
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(100m));
    }

    [Fact]
    public void Reserve_Should_ReturnInsufficientBalance_WhenAmountExceedsAvailable()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), AccountFixtures.Brl(100.01m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.InsufficientBalance);
        account.Reservations.ShouldBeEmpty();
        account.ReservedBalance.ShouldBe(Zero);
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(100m));
    }

    [Fact]
    public void Reserve_Should_ReturnInsufficientBalance_WhenAccountHasNoBalance()
    {
        // Arrange
        Account account = AccountFixtures.Open();

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), AccountFixtures.Brl(0.01m), AccountFixtures.Expiration, AccountFixtures.Now);

        // Assert
        result.Error.ShouldBe(AccountErrors.InsufficientBalance);
    }

    [Fact]
    public void Reserve_Should_ReturnInsufficientBalance_WhenOtherReservationsConsumeTheAvailable()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 70m, "res-1");

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-2"), AccountFixtures.Brl(40m), AccountFixtures.Expiration, AccountFixtures.Now);

        // Assert
        result.Error.ShouldBe(AccountErrors.InsufficientBalance);
        account.Reservations.Count.ShouldBe(1);
    }

    [Fact]
    public void Reserve_Should_SumReservedBalance_WhenThereAreSeveralOpenReservations()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        AccountFixtures.Reserve(account, 10m, "res-1");
        AccountFixtures.Reserve(account, 25.50m, "res-2");
        AccountFixtures.Reserve(account, 4.50m, "res-3");

        // Assert
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(40m));
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(60m));
    }

    [Fact]
    public void Reserve_Should_ReturnNonPositiveAmount_WhenAmountIsZero()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        DateTime? updatedBefore = account.UpdatedAtUtc;

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), Zero, AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReservationErrors.NonPositiveAmount);
        account.Reservations.ShouldBeEmpty();
        account.UpdatedAtUtc.ShouldBe(updatedBefore);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-3600)]
    public void Reserve_Should_ReturnInvalidExpiration_WhenExpirationIsNotInTheFuture(int offsetSeconds)
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(),
            AccountFixtures.Brl(10m),
            AccountFixtures.Now.AddSeconds(offsetSeconds),
            AccountFixtures.Now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReservationErrors.InvalidExpiration);
        account.Reservations.ShouldBeEmpty();
    }

    [Fact]
    public void Reserve_Should_Succeed_WhenExpirationIsOneSecondInTheFuture()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), AccountFixtures.Brl(10m), AccountFixtures.Now.AddSeconds(1), AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.Blocked)]
    public void Reserve_Should_ReturnBlocked_WhenAccountIsAwaitingBlockOrBlocked(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), AccountFixtures.Brl(10m), AccountFixtures.Expiration, AccountFixtures.Now);

        // Assert
        result.Error.ShouldBe(AccountErrors.Blocked);
        account.Reservations.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingClosing)]
    [InlineData(AccountStatus.Closed)]
    public void Reserve_Should_ReturnClosed_WhenAccountIsAwaitingClosingOrClosed(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.InStatus(status);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref(), AccountFixtures.Brl(10m), AccountFixtures.Expiration, AccountFixtures.Now);

        // Assert
        result.Error.ShouldBe(AccountErrors.Closed);
        account.Reservations.ShouldBeEmpty();
    }

    #endregion

    #region Reserve idempotency

    [Fact]
    public void Reserve_Should_ReturnExistingReservation_WhenSameIdentifierAndSameAmount()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation first = AccountFixtures.Reserve(account, 40m, "res-1");
        DateTime? updatedBefore = account.UpdatedAtUtc;

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-1"), AccountFixtures.Brl(40m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(first);
        account.Reservations.Count.ShouldBe(1);
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(40m));
        account.UpdatedAtUtc.ShouldBe(updatedBefore);
    }

    [Fact]
    public void Reserve_Should_ReturnExistingReservation_EvenWhenAvailableIsNowTooLow()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation first = AccountFixtures.Reserve(account, 100m, "res-1");

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-1"), AccountFixtures.Brl(100m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(first);
    }

    [Fact]
    public void Reserve_Should_ReturnConflict_WhenSameIdentifierWithDifferentAmount()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m, "res-1");

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-1"), AccountFixtures.Brl(41m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.ReconciliationIdentifierConflict(AccountFixtures.Ref("res-1")));
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        account.Reservations.Count.ShouldBe(1);
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(40m));
    }

    [Fact]
    public void Reserve_Should_ReturnExistingReservation_WhenItWasAlreadyConfirmed()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation first = AccountFixtures.Reserve(account, 40m, "res-1");
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-1"), AccountFixtures.Brl(40m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(first);
        result.Value.Status.ShouldBe(ReservationStatus.Confirmed);
        account.Reservations.Count.ShouldBe(1);
        account.ReservedBalance.ShouldBe(Zero);
    }

    [Fact]
    public void Reserve_Should_ReturnExistingReservation_WhenItWasAlreadyReleased()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation first = AccountFixtures.Reserve(account, 40m, "res-1");
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-1"), AccountFixtures.Brl(40m), AccountFixtures.Expiration, AccountFixtures.Later);

        // Assert
        result.Value.ShouldBeSameAs(first);
        result.Value.Status.ShouldBe(ReservationStatus.Released);
        account.ReservedBalance.ShouldBe(Zero);
    }

    [Fact]
    public void Reserve_Should_CreateSeparateReservations_WhenIdentifiersAreDifferent()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Reservation first = AccountFixtures.Reserve(account, 10m, "res-1");
        Reservation second = AccountFixtures.Reserve(account, 10m, "res-2");

        // Assert
        first.ShouldNotBeSameAs(second);
        first.Id.ShouldNotBe(second.Id);
        account.Reservations.Count.ShouldBe(2);
    }

    #endregion

    #region ReleaseReservation

    [Fact]
    public void ReleaseReservation_Should_ReleaseAndRestoreAvailable_WhenReservationIsOpen()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        reservation.Status.ShouldBe(ReservationStatus.Released);
        reservation.ResolvedAtUtc.ShouldBe(AccountFixtures.Later);
        reservation.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.ReservedBalance.ShouldBe(Zero);
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(100m));
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void ReleaseReservation_Should_NotCreateMovement()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);

        // Act
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        account.Movements.Count.ShouldBe(1);
    }

    [Fact]
    public void ReleaseReservation_Should_AllowReservingTheAmountAgain()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 100m, "res-1");
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result<Reservation> result = account.Reserve(
            AccountFixtures.Ref("res-2"), AccountFixtures.Brl(100m), AccountFixtures.Expiration, AccountFixtures.Now);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void ReleaseReservation_Should_ReturnSuccessWithoutEffect_WhenReservationIsAlreadyReleased()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        reservation.Status.ShouldBe(ReservationStatus.Released);
        reservation.ResolvedAtUtc.ShouldBe(AccountFixtures.Now);
    }

    [Fact]
    public void ReleaseReservation_Should_ReturnAlreadyConfirmed_WhenReservationWasConfirmed()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReservationErrors.AlreadyConfirmed);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        reservation.Status.ShouldBe(ReservationStatus.Confirmed);
    }

    [Fact]
    public void ReleaseReservation_Should_ReturnNotFound_WhenIdentifierHasNoReservation()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("unknown"), AccountFixtures.Now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReservationErrors.NotFound(AccountFixtures.Ref("unknown")));
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.AwaitingClosing)]
    public void ReleaseReservation_Should_Succeed_WhenAccountIsAwaitingBlockOrClosing(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);
        RequestStatus(account, status);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.ReservedBalance.ShouldBe(Zero);
        account.Status.ShouldBe(status);
    }

    [Fact]
    public void ReleaseReservation_Should_ReturnBlocked_WhenAccountIsBlocked()
    {
        // Arrange
        Account account = AccountWithResolvedReservation(AccountStatus.Blocked);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.Error.ShouldBe(AccountErrors.Blocked);
    }

    [Fact]
    public void ReleaseReservation_Should_ReturnClosed_WhenAccountIsClosed()
    {
        // Arrange
        Account account = AccountWithResolvedReservation(AccountStatus.Closed);

        // Act
        Result result = account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.Error.ShouldBe(AccountErrors.Closed);
    }

    #endregion

    #region ConfirmReservation

    [Fact]
    public void ConfirmReservation_Should_DebitBalanceAndConfirm_WhenReservationIsOpen()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        reservation.Status.ShouldBe(ReservationStatus.Confirmed);
        reservation.ResolvedAtUtc.ShouldBe(AccountFixtures.Later);
        reservation.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
        account.Balance.ShouldBe(AccountFixtures.Brl(60m));
        account.ReservedBalance.ShouldBe(Zero);
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(60m));
        account.UpdatedAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void ConfirmReservation_Should_CreateDebitMovementWithReservationIdentifier()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);

        // Act
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        account.Movements.Count.ShouldBe(2);
        AccountMovement movement = account.Movements.Last();
        movement.Type.ShouldBe(AccountMovementType.Debit);
        movement.Amount.ShouldBe(AccountFixtures.Brl(40m));
        movement.BalanceAfter.ShouldBe(AccountFixtures.Brl(60m));
        movement.ReconciliationIdentifier.ShouldBe(AccountFixtures.Ref("res-1"));
        movement.OccurredAtUtc.ShouldBe(AccountFixtures.Later);
    }

    [Fact]
    public void ConfirmReservation_Should_Succeed_WhenReservationConsumesAllAvailable()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 100m);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(Zero);
        account.ReservedBalance.ShouldBe(Zero);
        account.AvailableBalance.ShouldBe(Zero);
    }

    [Fact]
    public void ConfirmReservation_Should_KeepOtherReservationsOpen()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 30m, "res-1");
        Reservation other = AccountFixtures.Reserve(account, 50m, "res-2");

        // Act
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        other.Status.ShouldBe(ReservationStatus.Open);
        account.Balance.ShouldBe(AccountFixtures.Brl(70m));
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(50m));
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(20m));
    }

    [Fact]
    public void ConfirmReservation_Should_Succeed_WhenReservationIsExpiredButStillOpen()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        DateTime afterExpiration = AccountFixtures.Expiration.AddDays(10);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), afterExpiration);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        reservation.Status.ShouldBe(ReservationStatus.Confirmed);
        account.Balance.ShouldBe(AccountFixtures.Brl(60m));
    }

    [Fact]
    public void ConfirmReservation_Should_ReturnSuccessWithoutNewMovement_WhenAlreadyConfirmed()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Movements.Count.ShouldBe(2);
        account.Balance.ShouldBe(AccountFixtures.Brl(60m));
        reservation.ResolvedAtUtc.ShouldBe(AccountFixtures.Now);
    }

    [Fact]
    public void ConfirmReservation_Should_ReturnAlreadyReleased_WhenReservationWasReleased()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReservationErrors.AlreadyReleased);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        reservation.Status.ShouldBe(ReservationStatus.Released);
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
        account.Movements.Count.ShouldBe(1);
    }

    [Fact]
    public void ConfirmReservation_Should_ReturnNotFound_WhenIdentifierHasNoReservation()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("unknown"), AccountFixtures.Now);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ReservationErrors.NotFound(AccountFixtures.Ref("unknown")));
        account.Balance.ShouldBe(AccountFixtures.Brl(100m));
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.AwaitingClosing)]
    public void ConfirmReservation_Should_Succeed_WhenAccountIsAwaitingBlockOrClosing(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 40m);
        RequestStatus(account, status);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.Balance.ShouldBe(AccountFixtures.Brl(60m));
        account.Status.ShouldBe(status);
    }

    [Fact]
    public void ConfirmReservation_Should_ReturnBlocked_WhenAccountIsBlocked()
    {
        // Arrange
        Account account = AccountWithResolvedReservation(AccountStatus.Blocked);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.Error.ShouldBe(AccountErrors.Blocked);
    }

    [Fact]
    public void ConfirmReservation_Should_ReturnClosed_WhenAccountIsClosed()
    {
        // Arrange
        Account account = AccountWithResolvedReservation(AccountStatus.Closed);

        // Act
        Result result = account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        result.Error.ShouldBe(AccountErrors.Closed);
    }

    #endregion

    #region ReleaseExpiredReservations

    [Fact]
    public void ReleaseExpiredReservations_Should_ReleaseOnlyOpenExpiredReservations()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        DateTime now = AccountFixtures.Now;
        Reservation expired = AccountFixtures.Reserve(account, 10m, "expired", now.AddMinutes(10));
        Reservation active = AccountFixtures.Reserve(account, 20m, "active", now.AddHours(5));
        Reservation confirmed = AccountFixtures.Reserve(account, 30m, "confirmed", now.AddMinutes(10));
        account.ConfirmReservation(AccountFixtures.Ref("confirmed"), now);
        DateTime check = now.AddHours(1);

        // Act
        Result result = account.ReleaseExpiredReservations(check);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        expired.Status.ShouldBe(ReservationStatus.Released);
        expired.ResolvedAtUtc.ShouldBe(check);
        active.Status.ShouldBe(ReservationStatus.Open);
        confirmed.Status.ShouldBe(ReservationStatus.Confirmed);
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(20m));
        account.Balance.ShouldBe(AccountFixtures.Brl(70m));
        account.UpdatedAtUtc.ShouldBe(check);
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_ReleaseReservation_WhenExpirationEqualsNow()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        DateTime expiration = AccountFixtures.Now.AddMinutes(10);
        Reservation reservation = AccountFixtures.Reserve(account, 10m, "res-1", expiration);

        // Act
        account.ReleaseExpiredReservations(expiration);

        // Assert
        reservation.Status.ShouldBe(ReservationStatus.Released);
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_KeepReservation_WhenExpirationIsOneSecondAway()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        DateTime expiration = AccountFixtures.Now.AddMinutes(10);
        Reservation reservation = AccountFixtures.Reserve(account, 10m, "res-1", expiration);

        // Act
        account.ReleaseExpiredReservations(expiration.AddSeconds(-1));

        // Assert
        reservation.Status.ShouldBe(ReservationStatus.Open);
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_ReleaseAllExpired_WhenThereAreSeveral()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 10m, "r1", AccountFixtures.Now.AddMinutes(1));
        AccountFixtures.Reserve(account, 10m, "r2", AccountFixtures.Now.AddMinutes(2));
        AccountFixtures.Reserve(account, 10m, "r3", AccountFixtures.Now.AddMinutes(3));

        // Act
        account.ReleaseExpiredReservations(AccountFixtures.Now.AddMinutes(5));

        // Assert
        account.Reservations.ShouldAllBe(r => r.Status == ReservationStatus.Released);
        account.ReservedBalance.ShouldBe(Zero);
        account.AvailableBalance.ShouldBe(AccountFixtures.Brl(100m));
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_ReturnSuccessWithoutTouchingAccount_WhenNothingExpired()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 10m);
        DateTime? updatedBefore = account.UpdatedAtUtc;

        // Act
        Result result = account.ReleaseExpiredReservations(AccountFixtures.Now.AddMinutes(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        account.UpdatedAtUtc.ShouldBe(updatedBefore);
        account.ReservedBalance.ShouldBe(AccountFixtures.Brl(10m));
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_ReturnSuccess_WhenAccountHasNoReservations()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);

        // Act
        Result result = account.ReleaseExpiredReservations(AccountFixtures.Later);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_NotCreateMovements()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 10m, "res-1", AccountFixtures.Now.AddMinutes(1));

        // Act
        account.ReleaseExpiredReservations(AccountFixtures.Now.AddHours(1));

        // Assert
        account.Movements.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(AccountStatus.AwaitingBlock)]
    [InlineData(AccountStatus.AwaitingClosing)]
    public void ReleaseExpiredReservations_Should_Succeed_WhenAccountIsAwaitingBlockOrClosing(AccountStatus status)
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 10m, "res-1", AccountFixtures.Now.AddMinutes(1));
        RequestStatus(account, status);

        // Act
        Result result = account.ReleaseExpiredReservations(AccountFixtures.Now.AddHours(1));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        reservation.Status.ShouldBe(ReservationStatus.Released);
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_ReturnBlocked_WhenAccountIsBlocked()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.Blocked);

        // Act
        Result result = account.ReleaseExpiredReservations(AccountFixtures.Later);

        // Assert
        result.Error.ShouldBe(AccountErrors.Blocked);
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_ReturnClosed_WhenAccountIsClosed()
    {
        // Arrange
        Account account = AccountFixtures.InStatus(AccountStatus.Closed);

        // Act
        Result result = account.ReleaseExpiredReservations(AccountFixtures.Later);

        // Assert
        result.Error.ShouldBe(AccountErrors.Closed);
    }

    #endregion

    #region Domain events

    [Fact]
    public void ConfirmReservation_Should_RaiseReservationConfirmedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        reservation.ClearDomainEvents();

        // Act
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        reservation.DomainEvents.OfType<ReservationConfirmedDomainEvent>().Single().ReservationId.ShouldBe(reservation.Id);
        reservation.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void ConfirmReservation_Should_NotRaiseEventAgain_WhenAlreadyConfirmed()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);
        reservation.ClearDomainEvents();

        // Act
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        reservation.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void ReleaseReservation_Should_RaiseReservationReleasedDomainEvent()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        reservation.ClearDomainEvents();

        // Act
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        reservation.DomainEvents.OfType<ReservationReleasedDomainEvent>().Single().ReservationId.ShouldBe(reservation.Id);
        reservation.DomainEvents.Count.ShouldBe(1);
    }

    [Fact]
    public void ReleaseReservation_Should_NotRaiseEventAgain_WhenAlreadyReleased()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);
        reservation.ClearDomainEvents();

        // Act
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        reservation.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void ReleaseReservation_Should_NotRaiseEvent_WhenReservationWasConfirmed()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation reservation = AccountFixtures.Reserve(account, 40m);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now);
        reservation.ClearDomainEvents();

        // Act
        account.ReleaseReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Later);

        // Assert
        reservation.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void ReleaseExpiredReservations_Should_RaiseReservationExpiredDomainEvent_OnlyForExpiredOnes()
    {
        // Arrange
        Account account = AccountFixtures.OpenWithBalance(100m);
        Reservation expired = AccountFixtures.Reserve(account, 10m, "expired", AccountFixtures.Now.AddMinutes(1));
        Reservation active = AccountFixtures.Reserve(account, 10m, "active", AccountFixtures.Now.AddHours(5));
        expired.ClearDomainEvents();
        active.ClearDomainEvents();

        // Act
        account.ReleaseExpiredReservations(AccountFixtures.Now.AddHours(1));

        // Assert
        expired.DomainEvents.OfType<ReservationExpiredDomainEvent>().Single().ReservationId.ShouldBe(expired.Id);
        expired.DomainEvents.Count.ShouldBe(1);
        active.DomainEvents.ShouldBeEmpty();
    }

    #endregion

    #region Helpers

    private static void RequestStatus(Account account, AccountStatus status)
    {
        if (status == AccountStatus.AwaitingBlock)
        {
            account.RequestBlock(AccountFixtures.Now);
        }
        else
        {
            account.RequestClosing(AccountFixtures.Now);
        }
    }

    private static Account AccountWithResolvedReservation(AccountStatus finalStatus)
    {
        Account account = AccountFixtures.OpenWithBalance(100m);
        AccountFixtures.Reserve(account, 100m);
        account.ConfirmReservation(AccountFixtures.Ref("res-1"), AccountFixtures.Now).IsSuccess.ShouldBeTrue();

        Result completion = finalStatus == AccountStatus.Closed
            ? CloseAccount(account)
            : BlockAccount(account);
        completion.IsSuccess.ShouldBeTrue();
        account.Status.ShouldBe(finalStatus);

        return account;
    }

    private static Result CloseAccount(Account account)
    {
        account.RequestClosing(AccountFixtures.Now);
        return account.CompleteClosing(AccountFixtures.Now);
    }

    private static Result BlockAccount(Account account)
    {
        account.RequestBlock(AccountFixtures.Now);
        return account.CompleteBlock(AccountFixtures.Now);
    }

    #endregion
}
