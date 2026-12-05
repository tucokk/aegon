using System;
using Aegon.Common.Domain;

namespace Aegon.Modules.Example.Domain.Items;

public static class ItemErrors
{
    public static Error NotFound(Guid itemId) =>
        Error.NotFound("Items.NotFound", $"Item with identifier {itemId} was not found");

    public static Error NameRequired =>
        Error.Validation("Items.NameRequired", "The item name is required");

    public static Error NameTooLong(int maxLength) =>
        Error.Validation("Items.NameTooLong", $"The item name must be at most {maxLength} characters");

    public static Error DescriptionTooLong(int maxLength) =>
        Error.Validation("Items.DescriptionTooLong", $"The item description must be at most {maxLength} characters");
}
