using Aegon.Common.Domain;
using Aegon.Modules.Example.Domain.Items;

namespace Aegon.Modules.Example.Domain.UnitTests.Fixtures;

internal static class ItemFixtures
{
    internal const string DefaultName = "Sample item";
    internal const string DefaultDescription = "Sample description";
    internal static readonly DateTime DefaultUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    internal static Result<Item> CreateItemResult(
        string name = DefaultName,
        string? description = DefaultDescription,
        DateTime? utcNow = null) => Item.Create(name, description, utcNow ?? DefaultUtcNow);

    internal static Item CreateItem(
        string name = DefaultName,
        string? description = DefaultDescription,
        DateTime? utcNow = null) => CreateItemResult(name, description, utcNow).Value;
}
