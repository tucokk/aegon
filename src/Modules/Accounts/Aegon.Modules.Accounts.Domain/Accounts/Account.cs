using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts.Events;
using Aegon.Modules.Accounts.Domain.Accounts.Movements;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;

namespace Aegon.Modules.Accounts.Domain.Accounts;

public sealed class Account : Entity
{
    private const string DefaultAgency = "0001";

    private readonly List<AccountMovement> _accountMovements = [];
    private readonly List<Reservation> _reservations = []; 
    
    private Account()
    {
    }
    
    public Guid Id { get; private init; }
    public Guid CustomerId { get; private init; }
    public Money Balance { get; private set; }
    public string Agency { get; private init; }
    public AccountNumber AccountNumber { get; private init; }
    public AccountType Type { get; private init; }
    public AccountStatus Status { get; private set; }
    public DateTime OpenedAtUtc { get; private init; }
    public DateTime? UpdatedAtUtc { get; private set; }
    
    public IReadOnlyCollection<AccountMovement> Movements => _accountMovements.AsReadOnly();
    public IReadOnlyCollection<Reservation> Reservations => _reservations.AsReadOnly();
    public bool Deleted { get; private set; }

    public long Version { get; private set; }
    
    public Money ReservedBalance => Money.Create(
        _reservations
                .Where(r => r.Status == ReservationStatus.Open)
                .Sum(r => r.Amount.Amount),
        Balance.Currency).Value;

    public Money AvailableBalance => 
        Balance.Subtract(ReservedBalance).Value;

    public static Result<Account> Open(Customer customer, AccountNumber accountNumber, DateTime utcNow)
    {
        if (!customer.Status.IsActive)
        {
            return CustomerErrors.NotActive;
        }

        Account account = new()
        {
            Id = Guid.CreateVersion7(),
            CustomerId = customer.Id,
            Agency = DefaultAgency,
            AccountNumber = accountNumber,
            Type = AccountType.Payment,
            Status = AccountStatus.Active,
            OpenedAtUtc = utcNow,
            Balance = Money.Zero(Currency.Brl)
        };
        
        account.Raise(new AccountOpenedDomainEvent(account.Id));

        return account;
    }

    public Result Credit(Money amount, ReconciliationIdentifier reconciliationIdentifier, DateTime utcNow)
    {
        Error? accountStatusValidationError = ValidateIfCanStartOperation();
        if (accountStatusValidationError is not null)
        {
            return accountStatusValidationError;
        }
        
        return RegisterMovement(AccountMovementType.Credit, amount, reconciliationIdentifier, utcNow);
    }

    public Result Debit(Money amount, ReconciliationIdentifier reconciliationIdentifier, DateTime utcNow)
    {
        Error? accountStatusValidationError = ValidateIfCanStartOperation();
        if (accountStatusValidationError is not null)
        {
            return accountStatusValidationError;
        }
        
        if (!HasEnoughAvailableBalance(amount))
        {
            return AccountErrors.InsufficientBalance;
        }
        
        return RegisterMovement(AccountMovementType.Debit, amount, reconciliationIdentifier, utcNow);
    }

    public Result RequestBlock(DateTime utcNow)
    {
        if (!Status.IsActive)
        {
            return AccountErrors.InvalidStatusTransition;
        }

        Status = AccountStatus.AwaitingBlock;
        UpdatedAtUtc = utcNow;
        Raise(new AccountBlockRequestedDomainEvent(Id));

        return Result.Success();
    }

    public Result CompleteBlock(DateTime utcNow)
    {
        if (!Status.IsAwaitingBlock)
        {
            return AccountErrors.InvalidStatusTransition;
        }

        if (HasOpenReservations())
        {
            return AccountErrors.HasOpenReservations;
        }

        Status = AccountStatus.Blocked;
        UpdatedAtUtc = utcNow;
        Raise(new AccountBlockedDomainEvent(Id));

        return Result.Success();
    }

    public Result Unblock(DateTime utcNow)
    {
        if (Status is not (AccountStatus.AwaitingBlock or AccountStatus.Blocked))
        {
            return AccountErrors.InvalidStatusTransition;
        }

        Status = AccountStatus.Active;
        UpdatedAtUtc = utcNow;
        Raise(new AccountUnblockedDomainEvent(Id));

        return Result.Success();
    }

    public Result RequestClosing(DateTime utcNow)
    {
        if (Status is not (AccountStatus.Active or AccountStatus.Blocked))
        {
            return AccountErrors.InvalidStatusTransition;
        }
        
        Status = AccountStatus.AwaitingClosing;
        UpdatedAtUtc = utcNow;
        Raise(new AccountClosingRequestedDomainEvent(Id));
        
        return Result.Success();
    }

    public Result CompleteClosing(DateTime utcNow)
    {
        if (!Status.IsAwaitingClosing)
        {
            return AccountErrors.InvalidStatusTransition;
        }

        if (Balance.Amount != 0)
        {
            return AccountErrors.HasBalance;
        }
        
        if (HasOpenReservations())
        {
            return AccountErrors.HasOpenReservations;
        }
        
        Status = AccountStatus.Closed;
        UpdatedAtUtc = utcNow;
        Raise(new AccountClosedDomainEvent(Id));
        
        return Result.Success();
    }

    public Result<Reservation> Reserve(
        ReconciliationIdentifier reconciliationIdentifier,
        Money amount,
        DateTime expiresAtUtc,
        DateTime utcNow)
    {
        Error? accountStatusValidationError = ValidateIfCanStartOperation();
        if (accountStatusValidationError is not null)
        {
            return accountStatusValidationError;
        }

        Reservation? existingReservation = FindReservationByReconciliationIdentifier(reconciliationIdentifier);
        if (existingReservation is not null)
        {
            if (existingReservation.Amount == amount)
            {
                return existingReservation;
            }

            return AccountErrors.ReconciliationIdentifierConflict(reconciliationIdentifier);
        }

        if (!HasEnoughAvailableBalance(amount))
        {
            return AccountErrors.InsufficientBalance;
        }

        Result<Reservation> result = Reservation.Create(Id, reconciliationIdentifier, amount, expiresAtUtc, utcNow);
        if (!result.TryGetValue(out Reservation reservation, out Error reservationError))
        {
            return reservationError;
        }
        
        _reservations.Add(reservation);
        UpdatedAtUtc = utcNow;

        return reservation;
    }

    public Result ReleaseReservation(ReconciliationIdentifier identifier, DateTime utcNow)
    {
        Error? statusValidationError = ValidateIfCanCompleteOperation();
        if (statusValidationError is not null)
        {
            return statusValidationError;
        }
        
        Reservation? reservation = FindReservationByReconciliationIdentifier(identifier);
        if (reservation is null)
        {
            return ReservationErrors.NotFound(identifier);
        }

        Result reservationReleaseResult = reservation.Release(utcNow);
        if (reservationReleaseResult.IsFailure)
        {
            return reservationReleaseResult.Error;
        }

        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    public Result ConfirmReservation(ReconciliationIdentifier identifier, DateTime utcNow)
    {
        Error? statusValidationError = ValidateIfCanCompleteOperation();
        if (statusValidationError is not null)
        {
            return statusValidationError;
        }
        
        Reservation? reservation = FindReservationByReconciliationIdentifier(identifier);
        if (reservation is null)
        {
            return ReservationErrors.NotFound(identifier);
        }

        if (reservation.Status.IsConfirmed)
        {
            return Result.Success();
        }

        if (reservation.Status.IsReleased)
        {
            return ReservationErrors.AlreadyReleased;
        }

        Result debitResult = RegisterMovement(AccountMovementType.Debit, reservation.Amount, identifier, utcNow);
        if (debitResult.IsFailure)
        {
            return debitResult.Error;
        }
        
        Result reservationConfirmResult = reservation.Confirm(utcNow);
        if (reservationConfirmResult.IsFailure)
        {
            return reservationConfirmResult.Error;
        }
        
        return Result.Success();
    }

    public Result ReleaseExpiredReservations(DateTime utcNow)
    {
        Error? statusValidationError = ValidateIfCanCompleteOperation();
        if (statusValidationError is not null)
        {
            return statusValidationError;
        }
        
        List<Reservation> expiredReservations = _reservations
            .Where(r => r.Status.IsOpen && r.ExpiresAtUtc <= utcNow)
            .ToList();

        if (expiredReservations.Count == 0)
        {
            return Result.Success();
        }
        
        foreach (Reservation expiredReservation in expiredReservations)
        {
            Result releaseResult = expiredReservation.Expire(utcNow);
            if (releaseResult.IsFailure)
            {
                return releaseResult.Error;
            }
        }

        UpdatedAtUtc = utcNow;

        return Result.Success();
    }
    
    private Result RegisterMovement(
        AccountMovementType type, 
        Money amount, 
        ReconciliationIdentifier reconciliationIdentifier, 
        DateTime utcNow)
    {
        Result<Money> balanceRecalculationResult = type.IsCredit
            ? Balance.Sum(amount)
            : Balance.Subtract(amount);

        if (!balanceRecalculationResult.TryGetValue(out Money recalculatedBalance, out Error balanceError))
        {
            return balanceError;
        }

        Result<AccountMovement> movementCreationResult = AccountMovement
            .Create(Id, type, amount, recalculatedBalance, reconciliationIdentifier, utcNow);

        if (!movementCreationResult.TryGetValue(out AccountMovement movement, out Error movementError))
        {
            return movementError;
        }
        
        _accountMovements.Add(movement);

        Balance = recalculatedBalance;
        UpdatedAtUtc = utcNow;

        return Result.Success();
    }

    private Error? ValidateIfCanStartOperation()
    {
        if (Status is (AccountStatus.AwaitingBlock or AccountStatus.Blocked))
        {
            return AccountErrors.Blocked;
        }

        if (Status is (AccountStatus.AwaitingClosing or AccountStatus.Closed))
        {
            return AccountErrors.Closed;
        }

        return null;
    }

    private Error? ValidateIfCanCompleteOperation()
    {
        if (Status.IsClosed)
        {
            return AccountErrors.Closed;
        }

        if (Status.IsBlocked)
        {
            return AccountErrors.Blocked;
        }

        return null;
    }
        
    private Reservation? FindReservationByReconciliationIdentifier(ReconciliationIdentifier reconciliationIdentifier) =>
        _reservations.Find(r => r.ReconciliationIdentifier == reconciliationIdentifier);

    private bool HasEnoughAvailableBalance(Money amount) =>
        amount.Amount <= AvailableBalance.Amount;

    private bool HasOpenReservations() => 
        _reservations.Exists(r => r.Status == ReservationStatus.Open);
}