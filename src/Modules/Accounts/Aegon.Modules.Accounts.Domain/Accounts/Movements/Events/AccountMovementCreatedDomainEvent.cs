using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.Movements.Events;

public sealed class AccountMovementCreatedDomainEvent(Guid accountMovementId) : DomainEvent
{
    public Guid AccountMovementId { get; } = accountMovementId;
}