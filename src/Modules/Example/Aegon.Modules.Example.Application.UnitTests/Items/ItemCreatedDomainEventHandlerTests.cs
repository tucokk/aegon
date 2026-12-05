using Aegon.Common.Application.EventBus;
using Aegon.Modules.Example.Application.Items.CreateItem;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.IntegrationEvents;

namespace Aegon.Modules.Example.Application.UnitTests.Items;

public sealed class ItemCreatedDomainEventHandlerTests
{
    [Fact]
    public async Task Handle_Should_PublishItemCreatedIntegrationEvent()
    {
        // Arrange
        var itemId = Guid.NewGuid();
        var domainEvent = new ItemCreatedDomainEvent(itemId, "Sample item");

        IEventBus eventBus = Substitute.For<IEventBus>();
        var handler = new ItemCreatedDomainEventHandler(eventBus);

        // Act
        await handler.Handle(domainEvent, CancellationToken.None);

        // Assert
        await eventBus.Received(1).PublishAsync(
            Arg.Is<ItemCreatedIntegrationEvent>(integrationEvent =>
                integrationEvent.Id == domainEvent.Id &&
                integrationEvent.OccurredOnUtc == domainEvent.OccurredOnUtc &&
                integrationEvent.ItemId == itemId &&
                integrationEvent.Name == "Sample item"),
            Arg.Any<CancellationToken>());
    }
}
