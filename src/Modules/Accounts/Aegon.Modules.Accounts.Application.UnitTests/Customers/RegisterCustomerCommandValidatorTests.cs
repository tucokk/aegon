using Aegon.Modules.Accounts.Application.Customers.RegisterCustomer;
using Aegon.Modules.Accounts.Domain.Customers;
using FluentValidation.TestHelper;

namespace Aegon.Modules.Accounts.Application.UnitTests.Customers;

public sealed class RegisterCustomerCommandValidatorTests
{
    private const string ValidCpf = "52998224725";
    private const string ValidCnpj = "11222333000181";

    private readonly RegisterCustomerCommandValidator _validator = new();

    private static AddressRequest ValidAddress =>
        new("01310100", "SP", "São Paulo", "Avenida Paulista, 1000");

    private static RegisterCustomerCommand ValidPerson() =>
        new("Maria da Silva", null, ValidCpf, ValidAddress);

    private static RegisterCustomerCommand ValidBusiness() =>
        new("Padaria da Maria LTDA", "Padaria da Maria", ValidCnpj, ValidAddress);

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenPersonIsValid()
    {
        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(ValidPerson());

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Validator_Should_NotHaveErrors_WhenBusinessIsValid()
    {
        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(ValidBusiness());

        result.ShouldNotHaveAnyValidationErrors();
    }

    #region Name

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_Should_HaveError_WhenNameIsEmpty(string name)
    {
        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(ValidPerson() with { Name = name });

        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validator_Should_HaveError_WhenNameExceedsMaxLength()
    {
        string name = new('a', CustomerConstants.MaxNameLength + 1);

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(ValidPerson() with { Name = name });

        result.ShouldHaveValidationErrorFor(c => c.Name);
    }

    [Fact]
    public void Validator_Should_NotHaveError_WhenNameHasMaxLength()
    {
        string name = new('a', CustomerConstants.MaxNameLength);

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(ValidPerson() with { Name = name });

        result.ShouldNotHaveValidationErrorFor(c => c.Name);
    }

    #endregion

    #region Document

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("11111111111")]
    [InlineData("52998224726")]
    [InlineData("529.982.247-25")]
    [InlineData("11222333000180")]
    public void Validator_Should_HaveError_WhenDocumentIsInvalid(string document)
    {
        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(ValidPerson() with { Document = document });

        result.ShouldHaveValidationErrorFor(c => c.Document);
    }

    [Theory]
    [InlineData(ValidCpf)]
    [InlineData(ValidCnpj)]
    public void Validator_Should_NotHaveDocumentError_WhenDocumentIsValid(string document)
    {
        RegisterCustomerCommand command = ValidBusiness() with { Document = document };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldNotHaveValidationErrorFor(c => c.Document);
    }

    #endregion

    #region TradingName

    [Fact]
    public void Validator_Should_HaveError_WhenTradingNameExceedsMaxLength()
    {
        string tradingName = new('a', CustomerConstants.MaxTradingNameLength + 1);

        TestValidationResult<RegisterCustomerCommand> result =
            _validator.TestValidate(ValidBusiness() with { TradingName = tradingName });

        result.ShouldHaveValidationErrorFor(c => c.TradingName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_Should_HaveError_WhenCnpjHasNoTradingName(string? tradingName)
    {
        TestValidationResult<RegisterCustomerCommand> result =
            _validator.TestValidate(ValidBusiness() with { TradingName = tradingName });

        result.ShouldHaveValidationErrorFor(c => c.TradingName);
    }

    [Fact]
    public void Validator_Should_NotRequireTradingName_WhenDocumentIsCpf()
    {
        TestValidationResult<RegisterCustomerCommand> result =
            _validator.TestValidate(ValidPerson() with { TradingName = null });

        result.ShouldNotHaveValidationErrorFor(c => c.TradingName);
    }

    #endregion

    #region Address

    [Fact]
    public void Validator_Should_HaveError_WhenAddressIsNull()
    {
        RegisterCustomerCommand command = ValidPerson() with { Address = null! };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0131010")]
    [InlineData("013101000")]
    [InlineData("01310-10")]
    [InlineData("0131010A")]
    public void Validator_Should_HaveError_WhenPostalCodeIsInvalid(string postalCode)
    {
        RegisterCustomerCommand command = ValidPerson() with { Address = ValidAddress with { PostalCode = postalCode } };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address.PostalCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("S")]
    [InlineData("SPP")]
    [InlineData("sp")]
    [InlineData("S1")]
    public void Validator_Should_HaveError_WhenStateIsInvalid(string state)
    {
        RegisterCustomerCommand command = ValidPerson() with { Address = ValidAddress with { State = state } };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address.State);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_Should_HaveError_WhenCityIsEmpty(string city)
    {
        RegisterCustomerCommand command = ValidPerson() with { Address = ValidAddress with { City = city } };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address.City);
    }

    [Fact]
    public void Validator_Should_HaveError_WhenCityExceedsMaxLength()
    {
        string city = new('a', Address.MaxCityLength + 1);
        RegisterCustomerCommand command = ValidPerson() with { Address = ValidAddress with { City = city } };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address.City);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_Should_HaveError_WhenStreetIsEmpty(string street)
    {
        RegisterCustomerCommand command = ValidPerson() with { Address = ValidAddress with { Street = street } };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address.Street);
    }

    [Fact]
    public void Validator_Should_HaveError_WhenStreetExceedsMaxLength()
    {
        string street = new('a', Address.MaxStreetLength + 1);
        RegisterCustomerCommand command = ValidPerson() with { Address = ValidAddress with { Street = street } };

        TestValidationResult<RegisterCustomerCommand> result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(c => c.Address.Street);
    }

    #endregion
}
