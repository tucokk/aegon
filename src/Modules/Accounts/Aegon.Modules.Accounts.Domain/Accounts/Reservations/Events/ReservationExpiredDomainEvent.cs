using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.Reservations.Events;

public sealed class ReservationExpiredDomainEvent(Guid reservationId) : DomainEvent
{
    public Guid ReservationId { get; } = reservationId;
}
