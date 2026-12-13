using Aegon.Common.Application.Clock;
using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Abstractions.Data;
using Aegon.Modules.Accounts.Application.Accounts.UnblockAccount;
using Aegon.Modules.Accounts.Application.UnitTests.Abstractions;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.ExceptionExtensions;

namespace Aegon.Modules.Accounts.Application.UnitTests.Accounts;

public sealed class UnblockAccountCommandHandlerTests : BaseHandlerTest
{
    private const string Agency = "0001";
    private const string FirstAccountNumber = "00000001-9";

    private static readonly DateTime SeedUtcNow = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime UtcNow = new(2026, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Handle_Should_UnblockTheAccount_WhenItIsBlocked()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account seeded = await SeedAccountAsync(context, 1, blocked: true);
        UnblockAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<UnblockAccountResponse> result = await handler.Handle(
            new UnblockAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.AccountId.ShouldBe(seeded.Id);
        result.Value.Status.ShouldBe(nameof(AccountStatus.Active));
        result.Value.UpdatedAtUtc.ShouldBe(UtcNow);
    }

    [Fact]
    public async Task Handle_Should_PersistTheActiveStatus()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1, blocked: true);
        UnblockAccountCommandHandler handler = CreateHandler(context);

        // Act
        await handler.Handle(new UnblockAccountCommand(Agency, FirstAccountNumber), CancellationToken.None);

        // Assert
        Account account = await context.Accounts.AsNoTracking().SingleAsync();
        account.Status.ShouldBe(AccountStatus.Active);
        account.UpdatedAtUtc.ShouldBe(UtcNow);
    }

    [Fact]
    public async Task Handle_Should_KeepTheBalance_WhenTheAccountIsUnblocked()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        Account seeded = await SeedAccountAsync(context, 1);
        seeded.Credit("CARGA-0001", Domain.Common.Money.Create(500.00m).Value, SeedUtcNow);
        seeded.Block(SeedUtcNow);
        await context.SaveChangesAsync();
        UnblockAccountCommandHandler handler = CreateHandler(context);

        // Act
        await handler.Handle(new UnblockAccountCommand(Agency, FirstAccountNumber), CancellationToken.None);

        // Assert
        Account account = await context.Accounts.AsNoTracking().SingleAsync();
        account.Balance.Amount.ShouldBe(500.00m);
        account.AvailableBalance.Amount.ShouldBe(500.00m);
    }

    [Fact]
    public async Task Handle_Should_ReturnConflict_WhenTheAccountIsActive()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1);
        UnblockAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<UnblockAccountResponse> result = await handler.Handle(
            new UnblockAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.NotBlocked);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
        (await context.Accounts.AsNoTracking().SingleAsync()).Status.ShouldBe(AccountStatus.Active);
    }

    [Fact]
    public async Task Handle_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1, blocked: true);
        UnblockAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<UnblockAccountResponse> result = await handler.Handle(
            new UnblockAccountCommand(Agency, "00000099-0"),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        (await context.Accounts.AsNoTracking().SingleAsync()).Status.ShouldBe(AccountStatus.Blocked);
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
        await SeedAccountAsync(context, 1, blocked: true);
        UnblockAccountCommandHandler handler = CreateHandler(context);

        // Act
        Result<UnblockAccountResponse> result = await handler.Handle(
            new UnblockAccountCommand(agency, accountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBeOfType<ValidationError>();
        result.Error.Type.ShouldBe(ErrorType.Validation);
        (await context.Accounts.AsNoTracking().SingleAsync()).Status.ShouldBe(AccountStatus.Blocked);
    }

    [Fact]
    public async Task Handle_Should_ReturnConcurrentUpdate_WhenTheAccountWasChangedByAnotherOperation()
    {
        // Arrange
        await using AccountsDbContext context = CreateDbContext();
        await SeedAccountAsync(context, 1, blocked: true);

        IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new DbUpdateConcurrencyException());
        UnblockAccountCommandHandler handler = CreateHandler(context, unitOfWork);

        // Act
        Result<UnblockAccountResponse> result = await handler.Handle(
            new UnblockAccountCommand(Agency, FirstAccountNumber),
            CancellationToken.None);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.ConcurrentUpdate);
        result.Error.Type.ShouldBe(ErrorType.Conflict);
    }

    private static UnblockAccountCommandHandler CreateHandler(
        AccountsDbContext context,
        IUnitOfWork? unitOfWork = null)
    {
        IDateTimeProvider dateTimeProvider = Substitute.For<IDateTimeProvider>();
        dateTimeProvider.UtcNow.Returns(UtcNow);

        return new UnblockAccountCommandHandler(
            dateTimeProvider,
            context,
            unitOfWork ?? context,
            NullLogger<UnblockAccountCommandHandler>.Instance);
    }

    private static async Task<Account> SeedAccountAsync(AccountsDbContext context, long number, bool blocked = false)
    {
        Account account = Account.Open(Guid.NewGuid(), AccountNumber.Create(number).Value, SeedUtcNow);

        if (blocked)
        {
            account.Block(SeedUtcNow);
        }

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account;
    }
}
