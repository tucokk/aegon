using Aegon.Common.Domain;

namespace Aegon.Modules.Accounts.Domain.Customers.Events;

public class CustomerReactivatedDomainEvent(Guid customerId) : DomainEvent
{
    public Guid CustomerId { get; init; } = customerId;
}