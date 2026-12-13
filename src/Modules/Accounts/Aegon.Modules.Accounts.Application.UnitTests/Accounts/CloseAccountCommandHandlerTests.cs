using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Application.Accounts.CloseAccount;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.ExceptionExtensions;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class CloseAccountCommandHandlerTests : BaseHandlerTest
{
    private const string Agency = "0001";
    private const string FirstAccountNumber = "00000001-9";

    private static readonly DateTime SeedUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime UtcNow = new(2026, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Handle_Should_CloseTheAccount_WhenItHasNoBalance()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account seeded = await SeedAccountAsync(context, 1);
        CloseAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.AccountId.ShouldBe(seeded.Id);
        result.Value.Status.ShouldBe(nameof(AccountStatus.Closed));
        result.Value.UpdatedAtUtc.ShouldBe(UtcNow);
    }

    [Fact]
    public async Task Handle_Should_PersistTheClosedStatus()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CloseAccountCommandHandler handler = CreateHandler(context);

        // Act
        await handler.Handle(new CloseAccountCommand(Agency, FirstAccountNumber), CancellationToken.None);

        // Assert
        Account account = await context.Accounts.AsNoTracking().SingleAsync();
        account.Status.ShouldBe(AccountStatus.Closed);
        account.UpdatedAtUtc.ShouldBe(UtcNow);
        account.Balance.ShouldBe(Money.Zero);
    }

    [Fact]
    public async Task Handle_Should_CloseTheAccount_WhenItIsBlockedAndHasNoBalance()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1, blocked: true);
        CloseAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(nameof(AccountStatus.Closed));
    }

    [Fact]
    public async Task Handle_Should_ReturnHasBalance_AndKeepTheAccountActive_WhenTheBalanceIsTheSmallest()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1, balance: 0.01m);
        CloseAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.HasBalance);
        result.Error.Type.ShouldBe(ErrorType.Unprocessable);

        Account account = await context.Accounts.AsNoTracking().SingleAsync();
        account.Status.ShouldBe(AccountStatus.Active);
        account.Balance.Amount.ShouldBe(0.01m);
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenTheAccountIsAlreadyClosed()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CloseAccountCommandHandler handler = CreateHandler(context);
        await handler.Handle(new CloseAccountCommand(Agency, FirstAccountNumber), CancellationToken.None);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.AlreadyClosed);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        (await context.Accounts.AsNoTracking().SingleAsync()).Status.ShouldBe(AccountStatus.Closed);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        CloseAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(Agency, "00000099-0"),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        (await context.Accounts.AsNoTracking().SingleAsync()).Status.ShouldBe(AccountStatus.Active);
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
        CloseAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(agency, accountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBeOfType<ValidationError>();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        (await context.Accounts.AsNoTracking().SingleAsync()).Status.ShouldBe(AccountStatus.Active);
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
        CloseAccountCommandHandler handler = CreateHandler(context, unitOfWork);

        // Act
        Result<CloseAccountResponse> result = await handler.Handle(
            new CloseAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.ConcurrentUpdate);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    private static CloseAccountCommandHandler CreateHandler(
        AccountsDbContext context,
        IUnitOfWork? unitOfWork = null)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new CloseAccountCommandHandler(
            dateTimeProvider,
            context,
            unitOfWork ?? context,
            NullLogger<CloseAccountCommandHandler>.Instance);
    }

    private static async Task<Account> SeedAccountAsync(
        AccountsDbContext context,
        long number,
        bool blocked = false,
        decimal balance = 0m)
    {
        Account account = Account.Open(Guid.NewGuid(), AccountNumber.Create(number).Value, SeedUtcNow);

        if (balance > 0)
        {
            account.Credit("CARGA-0001", Money.Create(balance).Value, SeedUtcNow);
        }

        if (blocked)
        {
            account.Block(SeedUtcNow);
        }

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account;
    }
}
