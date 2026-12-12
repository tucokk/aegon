using Aegon.Modules.Accounts.Application.Accounts.CreditAccount;
using Aegon.Modules.Accounts.Domain.Movements;
using FluentValidation.TestHelper;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class CreditAccountCommandValidatorTests
{
    private const string ValidIdentifier = "CARGA-0001";
    private const decimal ValidAmount = 500.00m;

    private readonly CreditAccountCommandValidator _validator = new();

    // decimal is not a valid attribute argument, so the amounts come from TheoryData.
    public static TheoryData<decimal> NonPositiveAmounts => new()
    {
        0m,
        0.00m,
        -0.01m,
        -10.00m
    };

    public static TheoryData<decimal> AmountsWithMoreThanTwoDecimalPlaces => new()
    {
        10.001m,
        0.001m,
        1.234m
    };

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenCommandIsValid()
    {
        var command = new CreditAccountCommand("0001", "00000001-9", ValidIdentifier, ValidAmount);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenAmountIsOneCent()
    {
        var command = new CreditAccountCommand("0001", "00000001-9", ValidIdentifier, 0.01m);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [MemberData(nameof(NonPositiveAmounts))]
    public void Validator_Should_HaveMustBePositiveError_WhenAmountIsNotPositive(decimal amount)
    {
        var command = new CreditAccountCommand("0001", "00000001-9", ValidIdentifier, amount);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Amount)
            .WithErrorCode("Money.MustBePositive");
    }

    [Theory]
    [MemberData(nameof(AmountsWithMoreThanTwoDecimalPlaces))]
    public void Validator_Should_HaveTooManyDecimalPlacesError_WhenAmountHasMoreThanTwoDecimalPlaces(decimal amount)
    {
        var command = new CreditAccountCommand("0001", "00000001-9", ValidIdentifier, amount);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Amount)
            .WithErrorCode("Money.TooManyDecimalPlaces");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_Should_HaveIdentifierRequiredError_WhenIdentifierIsEmpty(string identifier)
    {
        var command = new CreditAccountCommand("0001", "00000001-9", identifier, ValidAmount);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Identifier)
            .WithErrorCode("Movements.IdentifierRequired");
    }

    [Fact]
    public void Validator_Should_HaveIdentifierTooLongError_WhenIdentifierExceedsTheLimit()
    {
        var command = new CreditAccountCommand(
            "0001",
            "00000001-9",
            new string('i', Movement.MaxIdentifierLength + 1),
            ValidAmount);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Identifier)
            .WithErrorCode("Movements.IdentifierTooLong");
    }

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenIdentifierHasExactlyTheMaximumLength()
    {
        var command = new CreditAccountCommand(
            "0001",
            "00000001-9",
            new string('i', Movement.MaxIdentifierLength),
            ValidAmount);

        TestValidationResult<CreditAccountCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(c => c.Identifier);
    }
}
