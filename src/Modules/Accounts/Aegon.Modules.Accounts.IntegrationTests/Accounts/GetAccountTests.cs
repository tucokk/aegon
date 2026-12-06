using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Accounts.GetAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Infrastructure.Database;
using Aegon.Modules.Accounts.IntegrationTests.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class GetAccountTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task GetAccount_Should_ReturnAccountWithCustomerData_WhenAccountExists()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync(balance: 150m);
        Account account = await LoadAccountAsync(accountId);

        // Act
        Result<AccountResponse> result = await SendAsync(new GetAccountQuery(accountId));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(accountId);
        result.Value.Agency.ShouldBe(account.Agency.Value);
        result.Value.AccountNumber.Sequence.ShouldBe(account.AccountNumber.Sequence);
        result.Value.AccountNumber.Digit.ShouldBe(account.AccountNumber.Digit);
        result.Value.Type.ShouldBe(AccountType.Payment.ToString());
        result.Value.Status.ShouldBe(AccountStatus.Active.ToString());
        result.Value.OpenedAtUtc.ShouldBe(account.OpenedAtUtc);
        result.Value.CustomerId.ShouldBe(account.CustomerId);
    }

    [Fact]
    public async Task GetAccount_Should_ReturnNotFound_WhenAccountDoesNotExist()
    {
        // Arrange
        Guid accountId = Guid.NewGuid();

        // Act
        Result<AccountResponse> result = await SendAsync(new GetAccountQuery(accountId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.NotFound(accountId));
    }

    [Fact]
    public async Task GetAccount_Should_ReturnNotFound_WhenAccountIsSoftDeleted()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();
        using (IServiceScope scope = CreateScope())
        {
            await Db(scope).Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE accounts.accounts SET deleted = true WHERE id = {accountId}");
        }

        // Act
        Result<AccountResponse> result = await SendAsync(new GetAccountQuery(accountId));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.NotFound(accountId));
    }

    [Fact]
    public async Task GetAccount_Should_ReturnBlockedStatus_WhenAccountIsBlocked()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();
        using (IServiceScope scope = CreateScope())
        {
            await Db(scope).Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE accounts.accounts SET status = {nameof(AccountStatus.Blocked)} WHERE id = {accountId}");
        }

        // Act
        Result<AccountResponse> result = await SendAsync(new GetAccountQuery(accountId));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Status.ShouldBe(AccountStatus.Blocked.ToString());
    }

    private async Task<Result<AccountResponse>> SendAsync(GetAccountQuery query)
    {
        using IServiceScope scope = CreateScope();

        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(query);
    }

    private async Task<Account> LoadAccountAsync(Guid accountId)
    {
        using IServiceScope scope = CreateScope();

        return await Db(scope).Accounts.SingleAsync(a => a.Id == accountId);
    }
}
