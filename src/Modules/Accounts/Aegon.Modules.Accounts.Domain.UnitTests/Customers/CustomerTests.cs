using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Domain.Customers.Events;
using Aegon.Modules.Accounts.Domain.UnitTests.Fixtures;
using Shouldly;

namespace Aegon.Modules.Accounts.Domain.UnitTests.Customers;

public sealed class CustomerTests
{
    #region Create

    [Fact]
    public void Create_Should_ReturnActivePerson_WhenDataIsValidCpf()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(
            utcNow: new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldNotBe(Guid.Empty);
        result.Value.Name.ShouldBe(CustomerFixtures.DefaultName);
        result.Value.TradingName.ShouldBeNull();
        result.Value.Document.Type.ShouldBe(DocumentType.CPF);
        result.Value.Document.Value.ShouldBe(CustomerFixtures.ValidCpf);
        result.Value.Address.ShouldBe(CustomerFixtures.DefaultAddress);
        result.Value.Status.ShouldBe(CustomerStatus.Active);
        result.Value.CreatedAtUtc.ShouldBe(new DateTime(2030, 6, 15, 8, 30, 0, DateTimeKind.Utc));
        result.Value.UpdatedAtUtc.ShouldBeNull();
        result.Value.InactivatedAtUtc.ShouldBeNull();
    }

    [Fact]
    public void Create_Should_ReturnActiveBusiness_WhenDataIsValidCnpj()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateBusinessResult();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Document.Type.ShouldBe(DocumentType.CNPJ);
        result.Value.Document.Value.ShouldBe(CustomerFixtures.ValidCnpj);
        result.Value.Name.ShouldBe("Padaria da Maria LTDA");
        result.Value.TradingName.ShouldBe(CustomerFixtures.DefaultTradingName);
        result.Value.Status.ShouldBe(CustomerStatus.Active);
    }

    [Fact]
    public void Create_Should_GenerateDifferentIds_WhenCalledMultipleTimes()
    {
        // Act
        Customer first = CustomerFixtures.CreatePerson();
        Customer second = CustomerFixtures.CreatePerson();

        // Assert
        first.Id.ShouldNotBe(second.Id);
    }

    [Fact]
    public void Create_Should_RaiseCustomerCreatedDomainEvent_WhenCustomerIsCreated()
    {
        // Act
        Customer customer = CustomerFixtures.CreatePerson();

        // Assert
        var domainEvent = customer.DomainEvents.Single().ShouldBeOfType<CustomerCreatedDomainEvent>();
        domainEvent.CustomerId.ShouldBe(customer.Id);
    }

    [Fact]
    public void Create_Should_TrimName_WhenNameHasSurroundingSpaces()
    {
        // Act
        Customer customer = CustomerFixtures.CreatePersonResult(name: "  Maria da Silva  ").Value;

        // Assert
        customer.Name.ShouldBe("Maria da Silva");
    }

    [Fact]
    public void Create_Should_TrimTradingName_WhenTradingNameHasSurroundingSpaces()
    {
        // Act
        Customer customer = CustomerFixtures.CreateBusinessResult(tradingName: "  Padaria da Maria  ").Value;

        // Assert
        customer.TradingName.ShouldBe("Padaria da Maria");
    }

    #endregion

    #region Create: name 

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Create_Should_ReturnNameRequired_WhenNameIsEmptyOrWhitespace(string name)
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(name: name);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NameRequired);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNameHasMaxLength()
    {
        // Arrange
        string name = new('n', CustomerConstants.MaxNameLength);

        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(name: name);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe(name);
    }

    [Fact]
    public void Create_Should_ReturnNameTooLong_WhenNameExceedsMaxLength()
    {
        // Arrange
        string name = new('n', CustomerConstants.MaxNameLength + 1);

        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(name: name);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NameTooLong(CustomerConstants.MaxNameLength));
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenNameHasMaxLengthAfterTrim()
    {
        // Arrange
        string name = $"  {new string('n', CustomerConstants.MaxNameLength)}  ";

        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(name: name);

        // Assert
        result.IsSuccess.ShouldBeTrue();
    }

    #endregion

    #region Create: trading name

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_ReturnTradingNameRequired_WhenCnpjHasNoTradingName(string? tradingName)
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateBusinessResult(tradingName: tradingName);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.TradingNameRequired);
    }

    [Fact]
    public void Create_Should_ReturnSuccess_WhenTradingNameHasMaxLength()
    {
        // Arrange
        string tradingName = new('t', CustomerConstants.MaxTradingNameLength);

        // Act
        Result<Customer> result = CustomerFixtures.CreateBusinessResult(tradingName: tradingName);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradingName.ShouldBe(tradingName);
    }

    [Fact]
    public void Create_Should_ReturnTradingNameTooLong_WhenTradingNameExceedsMaxLength()
    {
        // Arrange
        string tradingName = new('t', CustomerConstants.MaxTradingNameLength + 1);

        // Act
        Result<Customer> result = CustomerFixtures.CreateBusinessResult(tradingName: tradingName);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.TradingNameTooLong(CustomerConstants.MaxTradingNameLength));
    }

    [Fact]
    public void Create_Should_ReturnInvalidTradingName_WhenCpfHasTradingName()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(tradingName: "Padaria da Maria");

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.InvalidTradingName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Should_StoreNullTradingName_WhenCpfHasNoTradingName(string? tradingName)
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreatePersonResult(tradingName: tradingName);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradingName.ShouldBeNull();
    }

    #endregion

    #region Create: name validation order

    [Fact]
    public void Create_Should_ReturnNameRequired_WhenNameAndTradingNameAreInvalid()
    {
        // Act
        Result<Customer> result = CustomerFixtures.CreateBusinessResult(name: " ", tradingName: null);

        // Assert
        result.Error.ShouldBe(CustomerErrors.NameRequired);
    }

    #endregion

    #region Inactivate

    [Fact]
    public void Inactivate_Should_InactivateCustomer_WhenCustomerIsActive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.ClearDomainEvents();
        DateTime inactivatedAtUtc = new(2030, 7, 1, 10, 0, 0, DateTimeKind.Utc);

        // Act
        Result result = customer.Inactivate(inactivatedAtUtc);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        customer.Status.ShouldBe(CustomerStatus.Inactive);
        customer.InactivatedAtUtc.ShouldBe(inactivatedAtUtc);
        customer.UpdatedAtUtc.ShouldBe(inactivatedAtUtc);
    }

    [Fact]
    public void Inactivate_Should_RaiseCustomerInactivatedDomainEvent_WhenCustomerIsActive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.ClearDomainEvents();

        // Act
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);

        // Assert
        var domainEvent = customer.DomainEvents.Single().ShouldBeOfType<CustomerInactivatedDomainEvent>();
        domainEvent.CustomerId.ShouldBe(customer.Id);
    }

    [Fact]
    public void Inactivate_Should_ReturnAlreadyInactive_WhenCustomerIsAlreadyInactive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);
        customer.ClearDomainEvents();

        // Act
        Result result = customer.Inactivate(CustomerFixtures.DefaultUtcNow.AddDays(1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.AlreadyInactive);
        customer.InactivatedAtUtc.ShouldBe(CustomerFixtures.DefaultUtcNow);
        customer.DomainEvents.ShouldBeEmpty();
    }

    #endregion

    #region Reactivate

    [Fact]
    public void Reactivate_Should_ReactivateCustomer_WhenCustomerIsInactive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);
        customer.ClearDomainEvents();
        DateTime reactivatedAtUtc = CustomerFixtures.DefaultUtcNow.AddDays(10);

        // Act
        Result result = customer.Reactivate(reactivatedAtUtc);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        customer.Status.ShouldBe(CustomerStatus.Active);
        customer.InactivatedAtUtc.ShouldBeNull();
        customer.UpdatedAtUtc.ShouldBe(reactivatedAtUtc);
    }

    [Fact]
    public void Reactivate_Should_RaiseCustomerReactivatedDomainEvent_WhenCustomerIsInactive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);
        customer.ClearDomainEvents();

        // Act
        customer.Reactivate(CustomerFixtures.DefaultUtcNow.AddDays(1));

        // Assert
        var domainEvent = customer.DomainEvents.Single().ShouldBeOfType<CustomerReactivatedDomainEvent>();
        domainEvent.CustomerId.ShouldBe(customer.Id);
    }

    [Fact]
    public void Reactivate_Should_ReturnInvalidStatus_WhenCustomerIsActive()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.ClearDomainEvents();

        // Act
        Result result = customer.Reactivate(CustomerFixtures.DefaultUtcNow.AddDays(1));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.InvalidStatus);
        customer.Status.ShouldBe(CustomerStatus.Active);
        customer.UpdatedAtUtc.ShouldBeNull();
        customer.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void Reactivate_Should_AllowInactivatingAgain_WhenCustomerWasReactivated()
    {
        // Arrange
        Customer customer = CustomerFixtures.CreatePerson();
        customer.Inactivate(CustomerFixtures.DefaultUtcNow);
        customer.Reactivate(CustomerFixtures.DefaultUtcNow.AddDays(1));

        // Act
        Result result = customer.Inactivate(CustomerFixtures.DefaultUtcNow.AddDays(2));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        customer.Status.ShouldBe(CustomerStatus.Inactive);
    }

    #endregion
}
