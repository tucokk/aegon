using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Accounts.GetAccountMovements;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class GetAccountMovementsQueryHandlerTests : BaseHandlerTest
{
    private const string Agency = "0001";
    private const string FirstAccountNumber = "00000001-9";
    private const string SecondAccountNumber = "00000002-7";
    private const string MariaDocument = "11144477735";
    private const string JoaoDocument = "52998224725";

    private static readonly DateTime UtcNow = new(2026, 1, 31, 12, 0, 0, DateTimeKind.Utc);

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
    public async Task Handle_Should_ReturnTheCreditsNewestFirst_WithTheBalanceAfterEachOne()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account account = await SeedAccountAsync(context, MariaDocument, "Maria Souza", 1);
        await CreditAsync(context, account, "CARGA-0001", 500.00m, UtcNow.AddHours(-2));
        await CreditAsync(context, account, "CARGA-0002", 200.00m, UtcNow.AddHours(-1));
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Movements.Select(m => m.Identifier).ShouldBe(["CARGA-0002", "CARGA-0001"]);
        result.Value.Movements.Select(m => m.BalanceAfter).ShouldBe([700.00m, 500.00m]);
    }

    [Fact]
    public async Task Handle_Should_ReturnTheMovementData()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account account = await SeedAccountAsync(context, MariaDocument, "Maria Souza", 1);
        DateTime occurredAtUtc = UtcNow.AddHours(-3);
        await CreditAsync(context, account, "CARGA-0001", 500.00m, occurredAtUtc);
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        MovementItem movement = result.Value.Movements.ShouldHaveSingleItem();
        movement.Type.ShouldBe("Credit");
        movement.Amount.ShouldBe(500.00m);
        movement.Identifier.ShouldBe("CARGA-0001");
        movement.OccurredAtUtc.ShouldBe(occurredAtUtc);
        movement.BalanceAfter.ShouldBe(500.00m);
    }

    [Fact]
    public async Task Handle_Should_ReturnAnEmptyList_WhenTheAccountHasNoMovements()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, JoaoDocument, "João Silva", 2);
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, SecondAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Movements.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_Should_ReturnOnlyTheMovementsOfTheRequestedAccount()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account maria = await SeedAccountAsync(context, MariaDocument, "Maria Souza", 1);
        Account joao = await SeedAccountAsync(context, JoaoDocument, "João Silva", 2);
        await CreditAsync(context, maria, "CARGA-0001", 500.00m, UtcNow.AddHours(-2));
        await CreditAsync(context, joao, "CARGA-0002", 300.00m, UtcNow.AddHours(-1));
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, SecondAccountNumber),
            CancellationToken.None);

        // Assert
        result.Value.Movements.Select(m => m.Identifier).ShouldBe(["CARGA-0002"]);
    }

    [Fact]
    public async Task Handle_Should_IncludeAMovementOfExactlyThirtyDaysAgo()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account account = await SeedAccountAsync(context, MariaDocument, "Maria Souza", 1);
        await CreditAsync(context, account, "CARGA-0001", 500.00m, UtcNow.AddDays(-30));
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.Value.Movements.Select(m => m.Identifier).ShouldBe(["CARGA-0001"]);
    }

    [Fact]
    public async Task Handle_Should_LeaveOutMovementsOlderThanThirtyDays()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account account = await SeedAccountAsync(context, MariaDocument, "Maria Souza", 1);
        await CreditAsync(context, account, "CARGA-0001", 500.00m, UtcNow.AddDays(-30).AddTicks(-1));
        await CreditAsync(context, account, "CARGA-0002", 200.00m, UtcNow.AddDays(-1));
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        MovementItem movement = result.Value.Movements.ShouldHaveSingleItem();
        movement.Identifier.ShouldBe("CARGA-0002");
        movement.BalanceAfter.ShouldBe(700.00m);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(Agency, "00000099-0"),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        result.Error.Code.ShouldBe("Accounts.NotFound");
    }

    [Theory]
    [MemberData(nameof(InvalidInputs))]
    public async Task Handle_Should_ReturnValidationErrors_WhenTheInputIsInvalid(
        string agency,
        string accountNumber,
        string[] expectedCodes)
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        GetAccountMovementsQueryHandler handler = CreateHandler(context);

        // Act
        Result<GetAccountMovementsResponse> result = await handler.Handle(
            new GetAccountMovementsQuery(agency, accountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);

        ValidationError validationError = result.Error.ShouldBeOfType<ValidationError>();
        validationError.Errors.Select(e => e.Code).ShouldBe(expectedCodes, ignoreOrder: true);
    }

    private static GetAccountMovementsQueryHandler CreateHandler(AccountsDbContext context)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new GetAccountMovementsQueryHandler(dateTimeProvider, context);
    }

    private static async Task<Account> SeedAccountAsync(
        AccountsDbContext context,
        string document,
        string name,
        long number)
    {
        Customer customer = Customer.Create(Document.Create(document).Value, name, UtcNow).Value;
        Account account = Account.Open(customer.Id, AccountNumber.Create(number).Value, UtcNow);

        context.Customers.Add(customer);
        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account;
    }

    private static async Task CreditAsync(
        AccountsDbContext context,
        Account account,
        string identifier,
        decimal amount,
        DateTime occurredAtUtc)
    {
        context.Movements.Add(account.Credit(identifier, Money.Create(amount).Value, occurredAtUtc).Value);
        await context.SaveChangesAsync();
    }
}
