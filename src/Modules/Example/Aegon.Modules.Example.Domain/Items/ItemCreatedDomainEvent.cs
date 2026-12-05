using Aegon.Common.Domain;

namespace Aegon.Modules.Example.Domain.Items;

public sealed class ItemCreatedDomainEvent(Guid itemId, string name) : DomainEvent
{
    public Guid ItemId { get; init; } = itemId;
    public string Name { get; init; } = name;
}
