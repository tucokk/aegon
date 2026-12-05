using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Example.Application.Items.CreateItem;
using Aegon.Modules.Example.Application.UnitTests.Abstractions;
using Aegon.Modules.Example.Domain.Items;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Example.Application.UnitTests.Items;

public sealed class CreateItemCommandHandlerTests : BaseHandlerTest
{
    private static readonly DateTime UtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenNameIsEmpty()
    {
        // Arrange
        await using TestDbContext context = CreateDbContext();
        CreateItemCommandHandler handler = CreateHandler(context);
        var command = new CreateItemCommand(string.Empty, null);

        // Act
        Result<Guid> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ItemErrors.NameRequired);
        (await context.Items.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenNameExceedsMaxLength()
    {
        // Arrange
        await using TestDbContext context = CreateDbContext();
        CreateItemCommandHandler handler = CreateHandler(context);
        var command = new CreateItemCommand(new string('a', Item.NameMaxLength + 1), null);

        // Act
        Result<Guid> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ItemErrors.NameTooLong(Item.NameMaxLength));
        (await context.Items.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenDescriptionExceedsMaxLength()
    {
        // Arrange
        await using TestDbContext context = CreateDbContext();
        CreateItemCommandHandler handler = CreateHandler(context);
        var command = new CreateItemCommand("Sample item", new string('a', Item.DescriptionMaxLength + 1));

        // Act
        Result<Guid> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(ItemErrors.DescriptionTooLong(Item.DescriptionMaxLength));
        (await context.Items.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_PersistItemAndReturnItsId_WhenValid()
    {
        // Arrange
        await using TestDbContext context = CreateDbContext();
        CreateItemCommandHandler handler = CreateHandler(context);
        var command = new CreateItemCommand("Sample item", "Sample description");

        // Act
        Result<Guid> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        Item item = await context.Items.SingleAsync(i => i.Id == result.Value);
        item.Name.ShouldBe("Sample item");
        item.Description.ShouldBe("Sample description");
        item.CreatedAtUtc.ShouldBe(UtcNow);

        // SaveChanges was called through IUnitOfWork, so nothing is left pending in the change tracker.
        context.ChangeTracker.HasChanges().ShouldBeFalse();
    }

    private static CreateItemCommandHandler CreateHandler(TestDbContext context)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new CreateItemCommandHandler(context, context, dateTimeProvider);
    }
}
