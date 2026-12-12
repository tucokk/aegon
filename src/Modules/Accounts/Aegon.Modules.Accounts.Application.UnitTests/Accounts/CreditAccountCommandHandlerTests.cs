using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Application.Accounts.CreditAccount;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Movements;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.ExceptionExtensions;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class CreditAccountCommandHandlerTests : BaseHandlerTest
{
    private const string Agency = "0001";
    private const string FirstAccountNumber = "00000001-9";
    private const string Identifier = "CARGA-0001";

    private static readonly DateTime UtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Handle_Should_CreditTheAccount_WhenDataIsValid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.MovementId.ShouldNotBe(Guid.Empty);
        result.Value.Identifier.ShouldBe(Identifier);
        result.Value.Amount.ShouldBe(500.00m);
        result.Value.OccurredAtUtc.ShouldBe(UtcNow);
        result.Value.BalanceAfter.ShouldBe(500.00m);
    }

    [Fact]
    public async Task Handle_Should_PersistTheMovementAndTheNewBalance_WhenDataIsValid()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account seeded = await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Assert
        Movement movement = await context.Movements.AsNoTracking().SingleAsync();
        movement.AccountId.ShouldBe(seeded.Id);
        movement.Type.ShouldBe(MovementType.Credit);
        movement.Identifier.ShouldBe(Identifier);
        movement.Amount.Amount.ShouldBe(500.00m);
        movement.BalanceAfter.Amount.ShouldBe(500.00m);
        movement.OccurredAtUtc.ShouldBe(UtcNow);

        Account account = await context.Accounts.AsNoTracking().SingleAsync();
        account.Balance.Amount.ShouldBe(500.00m);
        account.AvailableBalance.Amount.ShouldBe(500.00m);
    }

    [Fact]
    public async Task Handle_Should_AccumulateTheBalance_WhenCreditedWithDifferentIdentifiers()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, "CARGA-0001", 500.00m),
            CancellationToken.None);
        Result<CreditAccountResponse> second = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, "CARGA-0002", 200.00m),
            CancellationToken.None);

        // Assert
        second.IsSuccess.ShouldBeTrue();
        second.Value.BalanceAfter.ShouldBe(700.00m);
        (await context.Movements.CountAsync()).ShouldBe(2);
        (await context.Accounts.AsNoTracking().SingleAsync()).Balance.Amount.ShouldBe(700.00m);
    }

    [Fact]
    public async Task Handle_Should_ReturnTheOriginalCredit_WhenTheSameCreditIsRepeated()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);
        var command = new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m);

        Result<CreditAccountResponse> first = await handler.Handle(command, CancellationToken.None);

        // Act
        Result<CreditAccountResponse> repeated = await handler.Handle(command, CancellationToken.None);

        // Assert
        repeated.IsSuccess.ShouldBeTrue();
        repeated.Value.ShouldBe(first.Value);
    }

    [Fact]
    public async Task Handle_Should_NotChangeTheBalance_WhenTheSameCreditIsRepeated()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);
        var command = new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m);

        await handler.Handle(command, CancellationToken.None);

        // Act
        await handler.Handle(command, CancellationToken.None);

        // Assert
        (await context.Movements.CountAsync()).ShouldBe(1);
        (await context.Accounts.AsNoTracking().SingleAsync()).Balance.Amount.ShouldBe(500.00m);
    }

    [Fact]
    public async Task Handle_Should_ReturnTheOriginalCredit_WhenRepeatedWithTheSameAmountAndDifferentScale()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        Result<CreditAccountResponse> first = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500m),
            CancellationToken.None);

        // Act
        Result<CreditAccountResponse> repeated = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Assert
        repeated.IsSuccess.ShouldBeTrue();
        repeated.Value.MovementId.ShouldBe(first.Value.MovementId);
        (await context.Movements.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenTheIdentifierWasUsedWithADifferentAmount()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 300.00m),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(MovementErrors.IdentifierAlreadyUsed(Identifier));
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        (await context.Movements.CountAsync()).ShouldBe(1);
        (await context.Accounts.AsNoTracking().SingleAsync()).Balance.Amount.ShouldBe(500.00m);
    }

    [Fact]
    public async Task Handle_Should_AcceptTheSameIdentifier_WhenItBelongsToAnotherAccount()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        await SeedAccountAsync(context, 2);
        CreditAccountCommandHandler handler = CreateHandler(context);

        await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, "00000002-7", Identifier, 300.00m),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Amount.ShouldBe(300.00m);
        result.Value.BalanceAfter.ShouldBe(300.00m);
        (await context.Movements.CountAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, "00000099-0", Identifier, 500.00m),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        (await context.Movements.CountAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData("00001", "00000001-9")] // agency too long
    [InlineData("0001", "00000001-8")] // wrong check digit
    [InlineData("0001", "1")] // malformed number
    public async Task Handle_Should_ReturnValidationError_WhenAgencyOrAccountNumberIsMalformed(
        string agency,
        string accountNumber)
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(agency, accountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBeOfType<ValidationError>();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        (await context.Movements.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Handle_Should_ReturnMustBePositive_WhenAmountIsZero()
    {
        // Arrange: the validator of the pipeline rejects this first; the handler still protects the domain.
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 0m),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(MoneyErrors.MustBePositive);
        (await context.Movements.CountAsync()).ShouldBe(0);
        (await context.Accounts.AsNoTracking().SingleAsync()).Balance.ShouldBe(Money.Zero);
    }

    // decimal is not a valid attribute argument, so the amounts come from TheoryData.
    public static TheoryData<decimal> InvalidMoneyAmounts => new()
    {
        -10.00m,
        10.001m
    };

    [Theory]
    [MemberData(nameof(InvalidMoneyAmounts))]
    public async Task Handle_Should_ReturnTheMoneyError_WhenAmountIsNotAValidMoney(decimal amount)
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CreditAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, amount),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        (await context.Movements.CountAsync()).ShouldBe(0);
        (await context.Accounts.AsNoTracking().SingleAsync()).Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public async Task Handle_Should_ReturnConcurrentUpdate_WhenTheAccountWasChangedByAnotherOperation()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);

        IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new DbUpdateConcurrencyException());
        CreditAccountCommandHandler handler = CreateHandler(context, unitOfWork);

        // Act
        Result<CreditAccountResponse> result = await handler.Handle(
            new CreditAccountCommand(Agency, FirstAccountNumber, Identifier, 500.00m),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.ConcurrentUpdate);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    private static CreditAccountCommandHandler CreateHandler(
        AccountsDbContext context,
        IUnitOfWork? unitOfWork = null)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new CreditAccountCommandHandler(
            dateTimeProvider,
            context,
            unitOfWork ?? context,
            NullLogger<CreditAccountCommandHandler>.Instance);
    }

    private static async Task<Account> SeedAccountAsync(AccountsDbContext context, long number)
    {
        Account account = Account.Open(Guid.NewGuid(), AccountNumber.Create(number).Value, UtcNow);

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account;
    }
}
