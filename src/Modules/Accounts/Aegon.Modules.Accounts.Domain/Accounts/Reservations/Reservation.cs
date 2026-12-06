using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Accounts.Reservations.Events;
using Aegon.Modules.Accounts.Domain.Common;

namespace Aegon.Modules.Accounts.Domain.Accounts.Reservations;

public sealed class Reservation : Entity
{
    private Reservation()
    {
    }
    
    public Guid Id { get; private init; }
    public Guid AccountId { get; private init; }
    public ReconciliationIdentifier ReconciliationIdentifier { get; private init; }
    public Money Amount { get; private init; }
    public ReservationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private init; }
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime? ResolvedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }
    
    public long Version { get; private set; }

    internal static Result<Reservation> Create(
        Guid accountId,
        ReconciliationIdentifier reconciliationIdentifier,
        Money amount,
        DateTime expiresAtUtc,
        DateTime utcNow)
    {
        if (amount.Amount == 0)
        {
            return ReservationErrors.NonPositiveAmount;
        }

        if (expiresAtUtc <= utcNow)
        {
            return ReservationErrors.InvalidExpiration;
        }

        Reservation reservation = new()
        {
            Id = Guid.CreateVersion7(),
            AccountId = accountId,
            ReconciliationIdentifier = reconciliationIdentifier,
            Amount = amount,
            Status = ReservationStatus.Open,
            CreatedAtUtc = utcNow,
            ExpiresAtUtc = expiresAtUtc
        };
        
        reservation.Raise(new ReservationCreatedDomainEvent(reservation.Id));

        return reservation;
    }

    internal Result Release(DateTime utcNow)
    {
        if (Status.IsReleased)
        {
            return Result.Success();
        }

        if (Status.IsConfirmed)
        {
            return ReservationErrors.AlreadyConfirmed;
        }

        Resolve(ReservationStatus.Released, utcNow);
        Raise(new ReservationReleasedDomainEvent(Id));

        return Result.Success();
    }

    internal Result Expire(DateTime utcNow)
    {
        if (Status.IsReleased)
        {
            return Result.Success();
        }

        if (Status.IsConfirmed)
        {
            return ReservationErrors.AlreadyConfirmed;
        }

        Resolve(ReservationStatus.Released, utcNow);
        Raise(new ReservationExpiredDomainEvent(Id));

        return Result.Success();
    }

    internal Result Confirm(DateTime utcNow)
    {
        if (Status.IsConfirmed)
        {
            return Result.Success();
        }

        if (Status.IsReleased)
        {
            return ReservationErrors.AlreadyReleased;
        }

        Resolve(ReservationStatus.Confirmed, utcNow);
        Raise(new ReservationConfirmedDomainEvent(Id));

        return Result.Success();
    }

    private void Resolve(ReservationStatus status, DateTime utcNow)
    {
        Status = status;
        UpdatedAtUtc = utcNow;
        ResolvedAtUtc = utcNow;
    }
}
