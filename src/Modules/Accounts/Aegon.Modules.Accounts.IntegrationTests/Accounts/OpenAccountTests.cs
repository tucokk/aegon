using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Accounts.OpenAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Aegon.Modules.Accounts.IntegrationTests.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class OpenAccountTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task OpenAccount_Should_PersistActiveAccountWithZeroBalance_WhenCustomerIsActive()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();

        // Act
        Result<OpenAccountCommandResponse> result = await SendAsync(new OpenAccountCommand(customerId));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.CustomerId.ShouldBe(customerId);
        result.Value.Agency.ShouldBe("0001");
        result.Value.Type.ShouldBe(AccountType.Payment.ToString());

        AccountNumber expectedNumber = AccountNumber.Parse(
            result.Value.AccountNumber.Sequence,
            result.Value.AccountNumber.Digit).Value;

        using IServiceScope scope = CreateScope();
        Account account = await Db(scope).Accounts.SingleAsync(a => a.Id == result.Value.Id);
        account.CustomerId.ShouldBe(customerId);
        account.Status.ShouldBe(AccountStatus.Active);
        account.Balance.Amount.ShouldBe(0m);
        account.AccountNumber.ShouldBe(expectedNumber);
        account.Version.ShouldBe(0);
    }

    [Fact]
    public async Task OpenAccount_Should_WriteAccountOpenedEventToOutbox()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();

        // Act
        Result<OpenAccountCommandResponse> result = await SendAsync(new OpenAccountCommand(customerId));

        // Assert
        result.IsSuccess.ShouldBeTrue();

        using IServiceScope scope = CreateScope();
        string pattern = $"%{result.Value.Id}%";
        List<string> types = await Db(scope).Database
            .SqlQuery<string>($"SELECT type AS \"Value\" FROM accounts.outbox_messages WHERE content::text LIKE {pattern}")
            .ToListAsync();

        types.ShouldContain(type => type.Contains("AccountOpened"));
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnNotFound_WhenCustomerDoesNotExist()
    {
        // Arrange
        Guid customerId = Guid.NewGuid();

        // Act
        Result<OpenAccountCommandResponse> result = await SendAsync(new OpenAccountCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotFound(customerId));
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnNotFound_WhenCustomerIsSoftDeleted()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();
        using (IServiceScope scope = CreateScope())
        {
            await Db(scope).Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE accounts.customers SET deleted = true WHERE id = {customerId}");
        }

        // Act
        Result<OpenAccountCommandResponse> result = await SendAsync(new OpenAccountCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotFound(customerId));
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnFailure_WhenCustomerIsInactive()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();
        using (IServiceScope scope = CreateScope())
        {
            AccountsDbContext db = Db(scope);
            Customer customer = await db.Customers.SingleAsync(c => c.Id == customerId);
            customer.Inactivate(Now).IsSuccess.ShouldBeTrue();
            await db.SaveChangesAsync();
        }

        // Act
        Result<OpenAccountCommandResponse> result = await SendAsync(new OpenAccountCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(CustomerErrors.NotActive);
        (await CountAccountsAsync(customerId)).ShouldBe(0);
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnConflict_WhenCustomerAlreadyHasAnAccount()
    {
        // Arrange
        Guid customerId = await SeedCustomerAsync();
        (await SendAsync(new OpenAccountCommand(customerId))).IsSuccess.ShouldBeTrue();

        // Act
        Result<OpenAccountCommandResponse> result = await SendAsync(new OpenAccountCommand(customerId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.AlreadyExists(customerId));
        (await CountAccountsAsync(customerId)).ShouldBe(1);
    }

    [Fact]
    public async Task OpenAccount_Should_GiveDifferentNumbers_ToDifferentCustomers()
    {
        // Arrange
        Guid first = await SeedCustomerAsync();
        Guid second = await SeedCustomerAsync();

        // Act
        Result<OpenAccountCommandResponse> firstResult = await SendAsync(new OpenAccountCommand(first));
        Result<OpenAccountCommandResponse> secondResult = await SendAsync(new OpenAccountCommand(second));

        // Assert
        firstResult.IsSuccess.ShouldBeTrue();
        secondResult.IsSuccess.ShouldBeTrue();
        firstResult.Value.AccountNumber.ShouldNotBe(secondResult.Value.AccountNumber);
    }

    private async Task<Result<OpenAccountCommandResponse>> SendAsync(OpenAccountCommand command)
    {
        using IServiceScope scope = CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command);
    }

    private async Task<int> CountAccountsAsync(Guid customerId)
    {
        using IServiceScope scope = CreateScope();

        return await Db(scope).Accounts.CountAsync(a => a.CustomerId == customerId);
    }
}
