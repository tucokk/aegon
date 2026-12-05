using Aegon.Common.Domain;
using Aegon.Modules.Example.Application.Items.GetItem;
using Aegon.Modules.Example.Application.UnitTests.Abstractions;
using Aegon.Modules.Example.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Example.Application.UnitTests.Items;

public sealed class GetItemQueryHandlerTests : BaseHandlerTest
{
    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenItemDoesNotExist()
    {
        // Arrange
        await using TestDbContext context = CreateDbContext();
        var handler = new GetItemQueryHandler(context);
        var itemId = Guid.NewGuid();

        // Act
        Result<ItemResponse> result = await handler.Handle(new GetItemQuery(itemId), CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ItemErrors.NotFound(itemId));
    }

    [Fact]
    public async Task Handle_Should_ReturnItem_WhenItExists()
    {
        // Arrange
        await using TestDbContext context = CreateDbContext();
        Item item = Item.Create("Sample item", "Sample description", new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc)).Value;
        context.Items.Add(item);
        await context.SaveChangesAsync();

        var handler = new GetItemQueryHandler(context);

        // Act
        Result<ItemResponse> result = await handler.Handle(new GetItemQuery(item.Id), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(item.Id);
        result.Value.Name.ShouldBe("Sample item");
        result.Value.Description.ShouldBe("Sample description");
        result.Value.CreatedAtUtc.ShouldBe(item.CreatedAtUtc);
    }
}
