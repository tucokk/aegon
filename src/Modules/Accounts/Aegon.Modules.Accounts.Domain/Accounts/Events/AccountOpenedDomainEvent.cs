using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.Events;

public sealed class AccountOpenedDomainEvent(Guid accountId) : DomainEvent
{
    public Guid AccountId { get; init; } = accountId;
}