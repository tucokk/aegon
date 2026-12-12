using Aegon.Modules.Accounts.Application.Accounts.OpenAccount;
using Aegon.Modules.Accounts.Domain.Customers;
using FluentValidation.TestHelper;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class OpenAccountCommandValidatorTests
{
    private const string ValidDocument = "11144477735";
    private const string ValidName = "Maria Souza";

    private readonly OpenAccountCommandValidator _validator = new();

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenCommandIsValid()
    {
        var command = new OpenAccountCommand(ValidDocument, ValidName, null);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("11144477736")] // wrong check digit
    [InlineData("1114447773")] // too short
    [InlineData("11111111111")] // repeated digits
    [InlineData("111.444.777-35")] // mask
    public void Validator_Should_HaveInvalidFormatError_WhenDocumentIsInvalid(string document)
    {
        var command = new OpenAccountCommand(document, ValidName, null);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Document)
            .WithErrorCode("Documents.InvalidFormat");
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Validator_Should_HaveInvalidFormatError_WhenDocumentIsEmpty(string? document)
    {
        var command = new OpenAccountCommand(document!, ValidName, null);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Document)
            .WithErrorCode("Documents.InvalidFormat");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Validator_Should_HaveNameRequiredError_WhenNameIsEmpty(string? name)
    {
        var command = new OpenAccountCommand(ValidDocument, name!, null);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Name)
            .WithErrorCode("Customers.NameRequired");
    }

    [Fact]
    public void Validator_Should_HaveNameTooLongError_WhenNameExceedsMaxLength()
    {
        var command = new OpenAccountCommand(ValidDocument, new string('n', Customer.MaxNameLength + 1), null);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Name)
            .WithErrorCode("Customers.NameTooLong");
    }

    [Fact]
    public void Validator_Should_NotHaveNameError_WhenNameHasMaxLength()
    {
        var command = new OpenAccountCommand(ValidDocument, new string('n', Customer.MaxNameLength), null);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validator_Should_HaveTradeNameNotAllowedError_WhenTradeNameIsInformed()
    {
        var command = new OpenAccountCommand(ValidDocument, ValidName, "Mercadinho");

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.TradeName)
            .WithErrorCode("Customers.TradeNameNotAllowed");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void Validator_Should_NotHaveTradeNameError_WhenTradeNameIsEmpty(string? tradeName)
    {
        var command = new OpenAccountCommand(ValidDocument, ValidName, tradeName);

        TestValidationResult<OpenAccountCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(c => c.TradeName);
    }
}
