using Aegon.Modules.Example.Application.Items.CreateItem;
using Aegon.Modules.Example.Domain.Items;
using FluentValidation.TestHelper;

namespace Aegon.Modules.Example.Application.UnitTests.Items;

public sealed class CreateItemCommandValidatorTests
{
    private readonly CreateItemCommandValidator _validator = new();

    [Fact]
    public void Validator_Should_HaveError_WhenNameIsEmpty()
    {
        var command = new CreateItemCommand(string.Empty, "Sample description");

        TestValidationResult<CreateItemCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validator_Should_HaveError_WhenNameExceedsMaxLength()
    {
        var command = new CreateItemCommand(new string('a', Item.NameMaxLength + 1), null);

        TestValidationResult<CreateItemCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validator_Should_HaveError_WhenDescriptionExceedsMaxLength()
    {
        var command = new CreateItemCommand("Sample item", new string('a', Item.DescriptionMaxLength + 1));

        TestValidationResult<CreateItemCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Description);
    }

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenCommandIsValid()
    {
        var command = new CreateItemCommand("Sample item", null);

        TestValidationResult<CreateItemCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
