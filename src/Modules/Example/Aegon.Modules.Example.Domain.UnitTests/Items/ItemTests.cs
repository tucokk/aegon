using Aegon.Common.Domain;
using Aegon.Modules.Example.Domain.Items;
using Aegon.Modules.Example.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Example.Domain.UnitTests.Items;

public sealed class ItemTests
{
    #region Create

    [Fact]
    public void Create_Should_ReturnSuccess_WhenDataIsValid()
    {
        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(
            name: "Notebook",
            description: "A/5 notebook",
            utcNow: new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldNotBe(Guid.Empty);
        result.Value.Name.ShouldBe("Notebook");
        result.Value.Description.ShouldBe("A/5 notebook");
        result.Value.CreatedAtUtc.ShouldBe(new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void Create_Should_GenerateDifferentIds_WhenCalledMultipleTimes()
    {
        // Act
        Item first = ItemFixtures.CreateItem();
        Item second = ItemFixtures.CreateItem();

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void Create_Should_RaiseItemCreatedDomainEvent_WhenItemIsCreated()
    {
        // Act
        Item item = ItemFixtures.CreateItem(name: "Notebook");

        // Assert
        var domainEvent = item.DomainEvents.Single().ShouldBeOfType<ItemCreatedDomainEvent>();
        domainEvent.ItemId.ShouldBe(item.Id);
        domainEvent.Name.ShouldBe("Notebook");
    }

    [Theory]
    [InlineData("A")]
    [InlineData("Item with accents: ção ✓")]
    [InlineData("  padded name  ")]
    public void Create_Should_PreserveName_WhenNameIsValid(string name)
    {
        // Act
        Item item = ItemFixtures.CreateItem(name: name);

        // Assert
        item.Name.ShouldBe(name);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNameHasMaxLength()
    {
        // Arrange
        string name = new('n', Item.NameMaxLength);

        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(name: name);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe(name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Short description")]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_Should_PreserveDescription_WhenDescriptionIsValid(string? description)
    {
        // Act
        Item item = ItemFixtures.CreateItem(description: description);

        // Assert
        item.Description.ShouldBe(description);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenDescriptionHasMaxLength()
    {
        // Arrange
        string description = new('d', Item.DescriptionMaxLength);

        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(description: description);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Description.ShouldBe(description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public void Create_Should_ReturnNameRequiredError_WhenNameIsNullEmptyOrWhitespace(string? name)
    {
        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(name: name!);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Items.NameRequired");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnNameTooLongError_WhenNameExceedsMaxLength()
    {
        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(name: new string('n', Item.NameMaxLength + 1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Items.NameTooLong");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnDescriptionTooLongError_WhenDescriptionExceedsMaxLength()
    {
        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(
            description: new string('d', Item.DescriptionMaxLength + 1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Items.DescriptionTooLong");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnNameError_WhenNameAndDescriptionAreBothInvalid()
    {
        // Act
        Result<Item> result = ItemFixtures.CreateItemResult(
            name: " ",
            description: new string('d', Item.DescriptionMaxLength + 1));

        // Assert
        result.Error.Code.ShouldBe("Items.NameRequired");
    }

    #endregion
}
