using System.Net;
using Aegon.Modules.Accounts.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class BlockAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string FirstAccountBlock = "backoffice/accounts/0001/00000001-9/block";
    private const string FirstAccountUnblock = "backoffice/accounts/0001/00000001-9/unblock";
    private const string FirstAccountCredits = "backoffice/accounts/0001/00000001-9/credits";
    private const string FirstAccount = "accounts/0001/00000001-9";

    private sealed record BlockDto(Guid AccountId, string Status, DateTime? UpdatedAtUtc);

    private sealed record AccountDto(string Status, decimal Balance, decimal AvailableBalance);

    public static TheoryData<string, string, string[]> MalformedAccounts => new()
    {
        { "0001", "00000001-8", ["AccountNumbers.InvalidCheckDigit"] },
        { "00001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "0001", "1", ["AccountNumbers.InvalidFormat"] },
        { "00001", "00000001-8", ["Agencies.InvalidFormat", "AccountNumbers.InvalidCheckDigit"] }
    };

    [Fact]
    public async Task BlockAccount_Should_ReturnOk_WithTheBlockedStatus()
    {
        // Arrange
        await OpenFundedAccountAsync();

        // Act
        HttpResponseMessage response = await HttpClient.PostAsync(FirstAccountBlock, null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        BlockDto? body = await response.Content.ReadFromJsonAsync<BlockDto>();
        body.ShouldNotBeNull();
        body.AccountId.ShouldNotBe(Guid.Empty);
        body.Status.ShouldBe("Blocked");
        body.UpdatedAtUtc.ShouldNotBeNull();
        body.UpdatedAtUtc.Value.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public async Task BlockAccount_Should_ShowTheBlockedStatusAndKeepTheBalances_InTheAccount()
    {
        // Arrange
        await OpenFundedAccountAsync();

        // Act
        await HttpClient.PostAsync(FirstAccountBlock, null);

        // Assert
        AccountDto account = await GetAccountAsync();
        account.Status.ShouldBe("Blocked");
        account.Balance.ShouldBe(500.00m);
        account.AvailableBalance.ShouldBe(500.00m);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnUnprocessableEntity_WhenTheAccountIsBlocked()
    {
        // Arrange
        await OpenFundedAccountAsync();
        await HttpClient.PostAsync(FirstAccountBlock, null);

        // Act
        HttpResponseMessage response = await CreditAsync("CARGA-0003", 100.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await GetTitleAsync(response)).ShouldBe("Accounts.Blocked");
    }

    [Fact]
    public async Task CreditAccount_Should_KeepTheBalanceAndNotCreateAMovement_WhenTheAccountIsBlocked()
    {
        // Arrange
        await OpenFundedAccountAsync();
        await HttpClient.PostAsync(FirstAccountBlock, null);

        // Act
        await CreditAsync("CARGA-0003", 100.00m);

        // Assert
        (await GetAccountAsync()).Balance.ShouldBe(500.00m);
        (await CountMovementsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnTheOriginalCredit_WhenTheSameCreditIsRepeatedAfterTheBlock()
    {
        // Arrange: a repeated request is not new money, so idempotency wins over the block.
        await OpenFundedAccountAsync();
        HttpResponseMessage first = await CreditAsync("CARGA-0003", 100.00m);
        await HttpClient.PostAsync(FirstAccountBlock, null);

        // Act
        HttpResponseMessage repeated = await CreditAsync("CARGA-0003", 100.00m);

        // Assert
        first.StatusCode.ShouldBe(HttpStatusCode.Created);
        repeated.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await GetAccountAsync()).Balance.ShouldBe(600.00m);
        (await CountMovementsAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task BlockAccount_Should_ReturnConflict_WhenTheAccountIsAlreadyBlocked()
    {
        // Arrange
        await OpenFundedAccountAsync();
        await HttpClient.PostAsync(FirstAccountBlock, null);

        // Act
        HttpResponseMessage response = await HttpClient.PostAsync(FirstAccountBlock, null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Accounts.AlreadyBlocked");
        (await GetAccountAsync()).Status.ShouldBe("Blocked");
    }

    [Fact]
    public async Task UnblockAccount_Should_ReturnConflict_WhenTheAccountIsActive()
    {
        // Arrange
        await OpenFundedAccountAsync();

        // Act
        HttpResponseMessage response = await HttpClient.PostAsync(FirstAccountUnblock, null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Accounts.NotBlocked");
        (await GetAccountAsync()).Status.ShouldBe("Active");
    }

    [Fact]
    public async Task UnblockAccount_Should_ReturnOk_AndAllowCreditsAgain()
    {
        // Arrange
        await OpenFundedAccountAsync();
        await HttpClient.PostAsync(FirstAccountBlock, null);

        // Act
        HttpResponseMessage unblock = await HttpClient.PostAsync(FirstAccountUnblock, null);
        HttpResponseMessage credit = await CreditAsync("CARGA-0003", 100.00m);

        // Assert
        unblock.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await unblock.Content.ReadFromJsonAsync<BlockDto>())!.Status.ShouldBe("Active");
        credit.StatusCode.ShouldBe(HttpStatusCode.Created);

        AccountDto account = await GetAccountAsync();
        account.Status.ShouldBe("Active");
        account.Balance.ShouldBe(600.00m);
    }

    [Fact]
    public async Task BlockAccount_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await OpenFundedAccountAsync();

        // Act
        HttpResponseMessage block = await HttpClient.PostAsync("backoffice/accounts/0001/00000099-0/block", null);
        HttpResponseMessage unblock = await HttpClient.PostAsync("backoffice/accounts/0001/00000099-0/unblock", null);

        // Assert
        block.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        unblock.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetAccountAsync()).Status.ShouldBe("Active");
    }

    [Theory]
    [MemberData(nameof(MalformedAccounts))]
    public async Task BlockAccount_Should_ReturnBadRequest_WhenTheAccountIsMalformed(
        string agency,
        string accountNumber,
        string[] expectedCodes)
    {
        // Arrange
        await OpenFundedAccountAsync();

        // Act
        HttpResponseMessage response = await HttpClient.PostAsync(
            $"backoffice/accounts/{agency}/{accountNumber}/block",
            null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldBe(expectedCodes, ignoreOrder: true);
        (await GetAccountAsync()).Status.ShouldBe("Active");
    }

    private async Task OpenFundedAccountAsync()
    {
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await HttpClient.PostAsJsonAsync(FirstAccountCredits, new { identifier = "CARGA-0001", amount = 500.00m });
    }

    private Task<HttpResponseMessage> CreditAsync(string identifier, decimal amount) =>
        HttpClient.PostAsJsonAsync(FirstAccountCredits, new { identifier, amount });

    private async Task<AccountDto> GetAccountAsync()
    {
        HttpResponseMessage response = await HttpClient.GetAsync(FirstAccount);

        return (await response.Content.ReadFromJsonAsync<AccountDto>())!;
    }

    private Task<int> CountMovementsAsync() =>
        WithDbContextAsync(dbContext => dbContext.Movements.CountAsync());
}
