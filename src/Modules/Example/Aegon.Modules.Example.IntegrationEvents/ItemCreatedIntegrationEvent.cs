using Aegon.Common.Application.EventBus;

namespace Aegon.Modules.Example.IntegrationEvents;

public sealed class ItemCreatedIntegrationEvent(
    Guid id,
    DateTime occurredOnUtc,
    Guid itemId,
    string name) : IntegrationEvent(id, occurredOnUtc)
{
    public Guid ItemId { get; init; } = itemId;
    public string Name { get; init; } = name;
}
