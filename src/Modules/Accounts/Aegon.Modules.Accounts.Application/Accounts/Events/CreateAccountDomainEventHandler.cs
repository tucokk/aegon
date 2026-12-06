using Aegon.Common.Application.Messaging;
using Aegon.Modules.Accounts.Application.Accounts.OpenAccount;
using Aegon.Modules.Accounts.Domain.Customers.Events;
using MediatR;

namespace Aegon.Modules.Accounts.Application.Accounts.Events;

internal sealed class CreateAccountDomainEventHandler(ISender sender) : DomainEventHandler<CustomerCreatedDomainEvent>
{
    public override async Task Handle(
        CustomerCreatedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await sender.Send(new OpenAccountCommand(domainEvent.CustomerId), cancellationToken);
    }
}