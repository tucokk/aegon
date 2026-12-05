using Aegon.Common.Application.EventBus;
using Aegon.Common.Application.Messaging;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.IntegrationEvents;

namespace Aegon.Modules.Example.Application.Items.CreateItem;

internal sealed class ItemCreatedDomainEventHandler(IEventBus eventBus) : DomainEventHandler<ItemCreatedDomainEvent>
{
    public override async Task Handle(
        ItemCreatedDomainEvent domainEvent,
        CancellationToken cancellationToken = default)
    {
        await eventBus.PublishAsync(
            new ItemCreatedIntegrationEvent(
                domainEvent.Id,
                domainEvent.OccurredOnUtc,
                domainEvent.ItemId,
                domainEvent.Name),
            cancellationToken);
    }
}
