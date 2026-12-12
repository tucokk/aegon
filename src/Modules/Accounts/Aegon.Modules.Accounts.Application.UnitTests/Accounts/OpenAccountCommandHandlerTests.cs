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
