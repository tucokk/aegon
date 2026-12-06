using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.Events;

public sealed class AccountBlockedDomainEvent(Guid accountId) : DomainEvent
{
    public Guid AccountId { get; } = accountId;
}
