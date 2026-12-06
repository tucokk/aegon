using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Customers.RegisterCustomer;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aegon.Modules.Accounts.Application.UnitTests.Customers;

public sealed class RegisterCustomerCommandHandlerTests : BaseHandlerTest
{
    private const string ValidCpf = "52998224725";
    private const string ValidCnpj = "11222333000181";

    private static readonly DateTime UtcNow = 
        new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static AddressRequest ValidAddress =>
        new("01310100", "SP", "São Paulo", "Avenida Paulista, 1000");

    [Fact]
    public async Task Handle_Should_PersistPerson_AndReturnResponse_WhenCpfIsValid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var command = new RegisterCustomerCommand("  Maria da Silva  ", null, ValidCpf, ValidAddress);

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Name.ShouldBe("Maria da Silva");
        result.Value.TradingName.ShouldBeNull();
        result.Value.Document.ShouldBe(ValidCpf);
        result.Value.DocumentType.ShouldBe(DocumentType.CPF.ToString());
        result.Value.Status.ShouldBe(CustomerStatus.Active.ToString());
        result.Value.CreatedAtUtc.ShouldBe(UtcNow);

        // FindAsync reads the tracked entity: the in-memory provider cannot materialize complex properties by query.
        Customer? customer = await context.Customers.FindAsync(result.Value.Id);
        customer.ShouldNotBeNull();
        customer.Document.Value.ShouldBe(ValidCpf);
        customer.Address.PostalCode.ShouldBe("01310100");
        customer.Address.City.ShouldBe("São Paulo");

        // SaveChanges was called through IUnitOfWork, so nothing is left pending in the change tracker.
        context.ChangeTracker.HasChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task Handle_Should_PersistBusiness_WhenCnpjHasTradingName()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var command = new RegisterCustomerCommand("Padaria da Maria LTDA", "Padaria da Maria", ValidCnpj, ValidAddress);

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradingName.ShouldBe("Padaria da Maria");
        result.Value.DocumentType.ShouldBe(DocumentType.CNPJ.ToString());
        (await context.Customers.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenDocumentIsAlreadyRegistered()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var first = new RegisterCustomerCommand("Maria da Silva", null, ValidCpf, ValidAddress);
        var second = new RegisterCustomerCommand("Outra Pessoa", null, ValidCpf, ValidAddress);
        (await handler.Handle(first, CancellationToken.None)).IsSuccess.ShouldBeTrue();

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(second, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.AlreadyRegistered);
        (await context.Customers.CountAsync()).ShouldBe(1);
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("11111111111")]
    [InlineData("52998224726")]
    public async Task Handle_Should_ReturnFailure_WhenDocumentIsInvalid(string document)
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var command = new RegisterCustomerCommand("Maria da Silva", null, document, ValidAddress);

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(DocumentErrors.InvalidFormat);
        (await context.Customers.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenAddressIsInvalid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var command = new RegisterCustomerCommand(
            "Maria da Silva", null, ValidCpf, new AddressRequest("123", "SP", "São Paulo", "Rua A"));

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AddressErrors.InvalidPostalCode);
        (await context.Customers.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenCnpjHasNoTradingName()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var command = new RegisterCustomerCommand("Padaria da Maria LTDA", null, ValidCnpj, ValidAddress);

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.TradingNameRequired);
        (await context.Customers.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_WhenNameIsEmpty()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        RegisterCustomerCommandHandler handler = CreateHandler(context);
        var command = new RegisterCustomerCommand("   ", null, ValidCpf, ValidAddress);

        // Act
        Result<RegisterCustomerCommandResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NameRequired);
        (await context.Customers.CountAsync()).ShouldBe(0);
    }

    private static RegisterCustomerCommandHandler CreateHandler(AccountsDbContext context)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new RegisterCustomerCommandHandler(
            context,
            NullLogger<RegisterCustomerCommandHandler>.Instance,
            dateTimeProvider,
            context);
    }
}
