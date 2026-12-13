using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Customers;

public sealed class CustomerTests
{
    #region Create

    [Fact]
    public void Create_Should_ReturnSuccess_WhenDataIsValid()
    {
        // Arrange
        Document document = CustomerFixtures.CreateDocument("11144477735");
        var utcNow = new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc);

        // Act
        Result<Customer> result = Customer.Create(document, "Maria Souza", null, utcNow);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldNotBe(Guid.Empty);
        result.Value.Document.ShouldBe(document);
        result.Value.Name.ShouldBe("Maria Souza");
        result.Value.CreatedAtUtc.ShouldBe(utcNow);
    }

    [Fact]
    public void Create_Should_GenerateDifferentIds_WhenCalledMultipleTimes()
    {
        // Act
        Customer first = CustomerFixtures.CreateCustomer();
        Customer second = CustomerFixtures.CreateCustomer();

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    [Theory]
    [InlineData("A")]
    [InlineData("José da Conceição Ávila")]
    [InlineData("  padded name  ")]
    public void Create_Should_PreserveName_WhenNameIsValid(string name)
    {
        // Act
        Customer customer = CustomerFixtures.CreateCustomer(name: name);

        // Assert
        customer.Name.ShouldBe(name);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNameHasMaxLength()
    {
        // Arrange
        string name = new('n', Customer.MaxNameLength);

        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(name: name);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe(name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public void Create_Should_ReturnNameRequiredError_WhenNameIsNullEmptyOrWhitespace(string? name)
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(name: name!);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Customers.NameRequired");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnNameTooLongError_WhenNameExceedsMaxLength()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            name: new string('n', Customer.MaxNameLength + 1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Customers.NameTooLong");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    #endregion

    #region TradeName

    [Fact]
    public void Create_Should_KeepTheTradeName_WhenTheDocumentIsACnpj()
    {
        // Act
        Customer customer = CustomerFixtures.CreateCustomer(
            name: CustomerFixtures.DefaultCompanyName,
            document: CustomerFixtures.DefaultCnpj,
            tradeName: "Pão Quente");

        // Assert
        customer.Name.ShouldBe(CustomerFixtures.DefaultCompanyName);
        customer.TradeName.ShouldBe("Pão Quente");
        customer.Document.Type.ShouldBe(DocumentType.Cnpj);
    }

    [Theory]
    [InlineData(CustomerFixtures.DefaultCnpj)]
    [InlineData(CustomerFixtures.DefaultCpf)]
    public void Create_Should_HaveNoTradeName_WhenItIsNotInformed(string document)
    {
        // Act
        Customer customer = CustomerFixtures.CreateCustomer(document: document, tradeName: null);

        // Assert
        customer.TradeName.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\n")]
    public void Create_Should_HaveNoTradeName_WhenItIsBlank(string tradeName)
    {
        // Act
        Customer customer = CustomerFixtures.CreateCustomer(
            document: CustomerFixtures.DefaultCnpj,
            tradeName: tradeName);

        // Assert
        customer.TradeName.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_ReturnSuccessWithoutTradeName_WhenTheDocumentIsACpfAndTheTradeNameIsBlank()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            document: CustomerFixtures.DefaultCpf,
            tradeName: "   ");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradeName.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_TrimTheTradeName()
    {
        // Act
        Customer customer = CustomerFixtures.CreateCustomer(
            document: CustomerFixtures.DefaultCnpj,
            tradeName: "  Pão Quente  ");

        // Assert
        customer.TradeName.ShouldBe("Pão Quente");
    }

    [Fact]
    public void Create_Should_ReturnTradeNameNotAllowedError_WhenTheDocumentIsACpf()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            document: CustomerFixtures.DefaultCpf,
            tradeName: "Pão Quente");

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Customers.TradeNameNotAllowed");
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenTheTradeNameHasMaxLength()
    {
        // Arrange
        string tradeName = new('t', Customer.MaxTradeNameLength);

        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            document: CustomerFixtures.DefaultCnpj,
            tradeName: tradeName);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradeName.ShouldBe(tradeName);
    }

    [Fact]
    public void Create_Should_CountTheLengthOfTheTradeNameWithoutTheSurroundingSpaces()
    {
        // Arrange
        string tradeName = new('t', Customer.MaxTradeNameLength);

        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            document: CustomerFixtures.DefaultCnpj,
            tradeName: $"  {tradeName}  ");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradeName.ShouldBe(tradeName);
    }

    [Fact]
    public void Create_Should_ReturnTradeNameTooLongError_WhenTheTradeNameExceedsMaxLength()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            document: CustomerFixtures.DefaultCnpj,
            tradeName: new string('t', Customer.MaxTradeNameLength + 1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Customers.TradeNameTooLong");
        result.Error.Type.ShouldBe(ErrorType.Validation);
        result.Error.Description.ShouldContain(Customer.MaxTradeNameLength.ToString());
    }

    [Fact]
    public void Create_Should_ReturnNameRequiredError_BeforeValidatingTheTradeName()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateCustomerResult(
            name: " ",
            document: CustomerFixtures.DefaultCpf,
            tradeName: "Pão Quente");

        // Assert
        result.Error.Code.ShouldBe("Customers.NameRequired");
    }

    #endregion
}
