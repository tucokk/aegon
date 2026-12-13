using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.AccountNumber;
using Aegon.Modules.Accounts.Application.Accounts.OpenAccount;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class OpenAccountCommandHandlerTests : BaseHandlerTest
{
    private const string ValidDocument = "11144477735";
    private const string ValidName = "Maria Souza";
    private const string ValidCnpj = "11222333000181";
    private const string ValidCompanyName = "Padaria Pão Quente Ltda";

    private static readonly DateTime UtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly IAccountNumberSequenceResolver _sequenceResolver = 
        Substitute.For<IAccountNumberSequenceResolver>();

    public OpenAccountCommandHandlerTests()
    {
        _sequenceResolver.ResolveNextAsync(Arg.Any<CancellationToken>()).Returns(1L);
    }

    [Fact]
    public async Task Handle_Should_OpenAccount_WhenDataIsValid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidDocument, ValidName, null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CustomerName.ShouldBe(ValidName);
        result.Value.Document.ShouldBe(ValidDocument);
        result.Value.Agency.ShouldBe("0001");
        result.Value.AccountNumber.ShouldBe("00000001-9");
        result.Value.Type.ShouldBe(nameof(AccountType.Payment));
        result.Value.Status.ShouldBe(nameof(AccountStatus.Active));
    }

    [Fact]
    public async Task Handle_Should_PersistCustomerAndAccount_WhenDataIsValid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidDocument, ValidName, null);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        Customer customer = await context.Customers.SingleAsync();
        customer.Document.Value.ShouldBe(ValidDocument);
        customer.Name.ShouldBe(ValidName);
        customer.CreatedAtUtc.ShouldBe(UtcNow);

        Account account = await context.Accounts.SingleAsync();
        account.CustomerId.ShouldBe(customer.Id);
        account.Number.Number.ShouldBe(1);
        account.Agency.ShouldBe(Agency.Default);
        account.Status.ShouldBe(AccountStatus.Active);
        account.OpenedAtUtc.ShouldBe(UtcNow);
    }

    [Fact]
    public async Task Handle_Should_UseTheNextNumberFromTheSequence_WhenAnotherAccountIsOpened()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        _sequenceResolver.ResolveNextAsync(Arg.Any<CancellationToken>()).Returns(1L, 2L);

        // Act
        await handler.Handle(new OpenAccountCommand(ValidDocument, ValidName, null), CancellationToken.None);
        Result<OpenAccountResponse> second = await handler.Handle(
            new OpenAccountCommand("52998224725", "João Silva", null),
            CancellationToken.None);

        // Assert
        second.IsSuccess.ShouldBeTrue();
        second.Value.AccountNumber.ShouldBe("00000002-7");
        (await context.Accounts.CountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenDocumentIsAlreadyRegistered()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedCustomerAsync(context, ValidDocument);
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidDocument, "Another Name", null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.DocumentAlreadyRegistered(ValidDocument));
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        (await context.Customers.CountAsync()).ShouldBe(1);
        (await context.Accounts.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_NotConsumeTheSequence_WhenDocumentIsAlreadyRegistered()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedCustomerAsync(context, ValidDocument);
        OpenAccountCommandHandler handler = CreateHandler(context);

        // Act
        await handler.Handle(new OpenAccountCommand(ValidDocument, ValidName, null), CancellationToken.None);

        // Assert
        await _sequenceResolver.DidNotReceive().ResolveNextAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnInvalidFormat_WhenDocumentIsInvalid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand("11144477736", ValidName, null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(DocumentErrors.InvalidFormat);
        (await context.Customers.CountAsync()).ShouldBe(0);
        await _sequenceResolver.DidNotReceive().ResolveNextAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnNameRequired_WhenNameIsEmpty()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidDocument, " ", null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NameRequired);
        (await context.Customers.CountAsync()).ShouldBe(0);
        await _sequenceResolver.DidNotReceive().ResolveNextAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_ReturnOutOfRange_WhenSequenceIsExhausted()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        _sequenceResolver.ResolveNextAsync(Arg.Any<CancellationToken>()).Returns(AccountNumber.MaxNumber + 1);
        var command = new OpenAccountCommand(ValidDocument, ValidName, null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountNumberErrors.OutOfRange(AccountNumber.MinNumber, AccountNumber.MaxNumber));
        (await context.Customers.CountAsync()).ShouldBe(0);
        (await context.Accounts.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_OpenAnAccountForALegalEntity_WithTheTradeName()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidCnpj, ValidCompanyName, "Pão Quente");

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CustomerName.ShouldBe(ValidCompanyName);
        result.Value.TradeName.ShouldBe("Pão Quente");
        result.Value.Document.ShouldBe(ValidCnpj);
        result.Value.Agency.ShouldBe("0001");
        result.Value.AccountNumber.ShouldBe("00000001-9");
    }

    [Fact]
    public async Task Handle_Should_OpenAnAccountForALegalEntity_WithoutTheTradeName()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand("11444777000161", "Oficina Rápida Ltda", null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CustomerName.ShouldBe("Oficina Rápida Ltda");
        result.Value.TradeName.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_OpenAnAccount_WhenTheCnpjIsAlphanumeric()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand("12ABC34501DE35", "Alfa Comércio Ltda", null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Document.ShouldBe("12ABC34501DE35");
    }

    [Fact]
    public async Task Handle_Should_PersistTheTradeNameAndTheDocumentType_ForALegalEntity()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidCnpj, ValidCompanyName, "  Pão Quente  ");

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        Customer customer = await context.Customers.AsNoTracking().SingleAsync();
        customer.Document.Value.ShouldBe(ValidCnpj);
        customer.Document.Type.ShouldBe(DocumentType.Cnpj);
        customer.Name.ShouldBe(ValidCompanyName);
        customer.TradeName.ShouldBe("Pão Quente");
    }

    [Fact]
    public async Task Handle_Should_PersistNoTradeName_WhenItIsBlank()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidCnpj, ValidCompanyName, "   ");

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.TradeName.ShouldBeNull();
        (await context.Customers.AsNoTracking().SingleAsync()).TradeName.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_AndNotOpenAnAccount_WhenTheCnpjIsAlreadyRegistered()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedCustomerAsync(context, ValidCnpj);
        OpenAccountCommandHandler handler = CreateHandler(context);
        var command = new OpenAccountCommand(ValidCnpj, "Outra Empresa Ltda", null);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Customers.DocumentAlreadyRegistered");
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        (await context.Accounts.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_OpenTheAccount_WhenACpfAndACnpjAreRegisteredTogether()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedCustomerAsync(context, ValidDocument);
        OpenAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(
            new OpenAccountCommand(ValidCnpj, ValidCompanyName, null),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        (await context.Customers.CountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_ReturnInvalidFormat_WhenTheCnpjIsInvalid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(
            new OpenAccountCommand("11222333000182", ValidCompanyName, null),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Documents.InvalidFormat");
        (await context.Customers.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnTradeNameNotAllowed_WhenTheDocumentIsACpf()
    {
        // Arrange: the validator of the pipeline rejects this first; the handler still protects the domain.
        await using AccountsDbContext context = CreateDbContext();
        OpenAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<OpenAccountResponse> result = await handler.Handle(
            new OpenAccountCommand(ValidDocument, ValidName, "Mercadinho"),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Customers.TradeNameNotAllowed");
        (await context.Customers.CountAsync()).ShouldBe(0);
    }

    private OpenAccountCommandHandler CreateHandler(AccountsDbContext context)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new OpenAccountCommandHandler(
            dateTimeProvider,
            context,
            _sequenceResolver,
            context,
            NullLogger<OpenAccountCommandHandler>.Instance);
    }

    private static async Task SeedCustomerAsync(AccountsDbContext context, string document)
    {
        Customer customer = Customer.Create(Document.Create(document).Value, ValidName, UtcNow).Value;

        context.Customers.Add(customer);
        await context.SaveChangesAsync();
    }
}
