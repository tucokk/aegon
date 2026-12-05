using System;
using Aegon.Common.Domain;

namespace Aegon.Modules.Example.Domain.Items;

public sealed class Item : Entity
{
    public const int NameMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    private Item() {}

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public static Result<Item> Create(string name, string? description, DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ItemErrors.NameRequired;
        }

        if (name.Length > NameMaxLength)
        {
            return ItemErrors.NameTooLong(NameMaxLength);
        }

        if (description is not null && description.Length > DescriptionMaxLength)
        {
            return ItemErrors.DescriptionTooLong(DescriptionMaxLength);
        }

        var item = new Item
        {
            Id = Guid.NewGuid(),
            Name = name,
            Description = description,
            CreatedAtUtc = utcNow
        };

        item.Raise(new ItemCreatedDomainEvent(item.Id, item.Name));

        return item;
    }
}
