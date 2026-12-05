using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers.Events;

public sealed class CustomerCreatedDomainEvent(Guid customerId) : DomainEvent
{
    public Guid CustomerId { get; init; } = customerId;
}