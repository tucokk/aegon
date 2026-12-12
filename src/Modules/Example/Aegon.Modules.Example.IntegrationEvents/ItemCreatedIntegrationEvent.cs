using Aegon.Common.Application.EventBus;

namespace Aegon.Modules.Example.IntegrationEvents;

public sealed class ItemCreatedIntegrationEvent(
    Guid id,
    DateTime occurredAtUtc,
    Guid itemId,
    string name) : IntegrationEvent(id, occurredAtUtc)
{
    public Guid ItemId { get; init; } = itemId;
    public string Name { get; init; } = name;
}
