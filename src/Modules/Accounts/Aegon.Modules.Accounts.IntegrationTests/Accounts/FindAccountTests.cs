using Aegon.Common.Domain;
using Aegon.Modules.Accounts.Application.Accounts.FindAccount;
using Aegon.Modules.Accounts.Application.Accounts.GetAccount;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.IntegrationTests.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class FindAccountTests(IntegrationTestWebAppFactory factory) : PersistenceTestBase(factory)
{
    [Fact]
    public async Task FindAccount_Should_ReturnAccount_WhenAgencyAndNumberMatch()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync(balance: 150m);
        Account account = await LoadAccountAsync(accountId);

        // Act
        Result<AccountResponse> result = await SendAsync(ToQuery(account));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(accountId);
        result.Value.CustomerId.ShouldBe(account.CustomerId);
        result.Value.Agency.ShouldBe(account.Agency.Value);
        result.Value.AccountNumber.Sequence.ShouldBe(account.AccountNumber.Sequence);
        result.Value.AccountNumber.Digit.ShouldBe(account.AccountNumber.Digit);
        result.Value.Type.ShouldBe(AccountType.Payment.ToString());
        result.Value.Status.ShouldBe(AccountStatus.Active.ToString());
        result.Value.OpenedAtUtc.ShouldBe(account.OpenedAtUtc);
    }

    [Fact]
    public async Task FindAccount_Should_ReturnNotFound_WhenNumberDoesNotExist()
    {
        // Arrange
        AccountNumber missing = AccountNumber.Create(99_999_999).Value;

        // Act
        Result<AccountResponse> result = await SendAsync(
            new FindAccountQuery("0001", missing.Sequence, missing.Digit));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(AccountErrors.NotFound(Agency.Default, missing));
    }

    [Fact]
    public async Task FindAccount_Should_ReturnNotFound_WhenAgencyDiffers()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();
        Account account = await LoadAccountAsync(accountId);

        // Act
        Result<AccountResponse> result = await SendAsync(ToQuery(account) with { Agency = "9999" });

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
    }

    [Fact]
    public async Task FindAccount_Should_ReturnNotFound_WhenAccountIsSoftDeleted()
    {
        // Arrange
        Guid accountId = await SeedAccountAsync();
        Account account = await LoadAccountAsync(accountId);
        using (IServiceScope scope = CreateScope())
        {
            await Db(scope).Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE accounts.accounts SET deleted = true WHERE id = {accountId}");
        }

        // Act
        Result<AccountResponse> result = await SendAsync(ToQuery(account));

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Accounts.NotFound");
    }

    private static FindAccountQuery ToQuery(Account account) =>
        new(account.Agency.Value, account.AccountNumber.Sequence, account.AccountNumber.Digit);

    private async Task<Result<AccountResponse>> SendAsync(FindAccountQuery query)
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
