using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers.Events;

public sealed class CustomerInactivatedDomainEvent(Guid customerId) : DomainEvent
{
    public Guid CustomerId { get; init; } = customerId;
}