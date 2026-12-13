using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Accounts.GetAccount;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class GetAccountQueryHandlerTests : BaseHandlerTest
{
    private const string MariaDocument = "11144477735";
    private const string MariaName = "Maria Souza";
    private const string JoaoDocument = "52998224725";
    private const string JoaoName = "João Silva";

    private static readonly DateTime UtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static TheoryData<string, string, string[]> InvalidInputs => new()
    {
        { "00001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "", "00000001-9", ["Agencies.InvalidFormat"] },
        { "0001", "00000001-8", ["AccountNumbers.InvalidCheckDigit"] },
        { "0001", "1", ["AccountNumbers.InvalidFormat"] },
        { "0001", "00000000-0", ["AccountNumbers.InvalidFormat"] },
        { "0001", "", ["AccountNumbers.InvalidFormat"] },
        { "abc", "x", ["Agencies.InvalidFormat", "AccountNumbers.InvalidFormat"] },
        { "00001", "00000001-8", ["Agencies.InvalidFormat", "AccountNumbers.InvalidCheckDigit"] }
    };

    [Fact]
    public async Task Handle_Should_ReturnTheAccountData_WhenAccountExists()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        (Customer customer, Account account) = await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000001-9");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.AccountId.ShouldBe(account.Id);
        result.Value.CustomerName.ShouldBe(customer.Name);
        result.Value.Document.ShouldBe(MariaDocument);
        result.Value.Agency.ShouldBe("0001");
        result.Value.AccountNumber.ShouldBe("00000001-9");
        result.Value.Type.ShouldBe(nameof(AccountType.Payment));
        result.Value.Status.ShouldBe(nameof(AccountStatus.Active));
    }

    [Fact]
    public async Task Handle_Should_ReturnTheLegalNameTheTradeNameAndTheCnpj_WhenTheCustomerIsALegalEntity()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, "11222333000181", "Padaria Pão Quente Ltda", 1, "Pão Quente");
        GetAccountQueryHandler handler = new(context);

        // Act
        Result<GetAccountResponse> result = await handler.Handle(
            new GetAccountQuery("0001", "00000001-9"),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CustomerName.ShouldBe("Padaria Pão Quente Ltda");
        result.Value.TradeName.ShouldBe("Pão Quente");
        result.Value.Document.ShouldBe("11222333000181");
    }

    [Fact]
    public async Task Handle_Should_ReturnNoTradeName_WhenTheCustomerHasNone()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        GetAccountQueryHandler handler = new(context);

        // Act
        Result<GetAccountResponse> result = await handler.Handle(
            new GetAccountQuery("0001", "00000001-9"),
            CancellationToken.None);

        // Assert
        result.Value.TradeName.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_Should_ReturnZeroBalanceAndZeroAvailableBalance_WhenAccountWasJustOpened()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000001-9");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Balance.ShouldBe(0m);
        result.Value.AvailableBalance.ShouldBe(0m);
    }

    [Fact]
    public async Task Handle_Should_ReturnTheRequestedAccount_WhenThereAreSeveralAccounts()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        await SeedAccountAsync(context, JoaoDocument, JoaoName, 2);
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000002-7");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CustomerName.ShouldBe(JoaoName);
        result.Value.Document.ShouldBe(JoaoDocument);
        result.Value.AccountNumber.ShouldBe("00000002-7");
    }

    [Fact]
    public async Task Handle_Should_NotTrackTheEntities()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        context.ChangeTracker.Clear();
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000001-9");

        // Act
        await handler.Handle(query, CancellationToken.None);

        // Assert
        context.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenAccountDoesNotExist()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000099-0");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenThereAreNoAccounts()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000001-9");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenAgencyIsWellFormedButDifferent()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0002", "00000001-9");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
    }

    [Theory]
    [MemberData(nameof(InvalidInputs))]
    public async Task Handle_Should_ReturnValidationError_WhenAgencyOrAccountNumberIsInvalid(
        string agency,
        string accountNumber,
        string[] expectedCodes)
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, MariaDocument, MariaName, 1);
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery(agency, accountNumber);

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);

        ValidationError validationError = result.Error.ShouldBeOfType<ValidationError>();
        validationError.Errors.Select(e => e.Code).ShouldBe(expectedCodes, ignoreOrder: true);
    }

    [Fact]
    public async Task Handle_Should_ReturnOnlyTheInvalidFields_WhenJustOneInputIsInvalid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        GetAccountQueryHandler handler = new(context);
        var query = new GetAccountQuery("0001", "00000001-8");

        // Act
        Result<GetAccountResponse> result = await handler.Handle(query, CancellationToken.None);

        // Assert
        ValidationError validationError = result.Error.ShouldBeOfType<ValidationError>();
        validationError.Errors.ShouldHaveSingleItem().Code.ShouldBe("AccountNumbers.InvalidCheckDigit");
    }

    private static async Task<(Customer Customer, Account Account)> SeedAccountAsync(
        AccountsDbContext context,
        string document,
        string name,
        long number,
        string? tradeName = null)
    {
        Customer customer = Customer.Create(Document.Create(document).Value, name, UtcNow, tradeName).Value;
        Account account = Account.Open(customer.Id, AccountNumber.Create(number).Value, UtcNow);

        context.Customers.Add(customer);
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return (customer, account);
    }
}
