using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Accounts.Events;

public sealed class AccountClosingRequestedDomainEvent(Guid accountId) : DomainEvent
{
    public Guid AccountId { get; } = accountId;
}
