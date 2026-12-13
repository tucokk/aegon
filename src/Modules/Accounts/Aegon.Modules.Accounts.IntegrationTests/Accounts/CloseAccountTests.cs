using System.Net;
using Aegon.Modules.Accounts.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class CloseAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string JoaoDocument = "52998224725";
    private const string FirstAccount = "0001/00000001-9";
    private const string SecondAccount = "0001/00000002-7";

    private sealed record CloseDto(Guid AccountId, string Status, DateTime? UpdatedAtUtc);

    private sealed record AccountDto(string Status, decimal Balance, decimal AvailableBalance);

    private sealed record MovementsDto(List<object> Movements);

    public static TheoryData<string> ActionsOnAClosedAccount => new()
    {
        "block",
        "unblock",
        "close"
    };

    public static TheoryData<string, string, string[]> MalformedAccounts => new()
    {
        { "0001", "00000001-8", ["AccountNumbers.InvalidCheckDigit"] },
        { "00001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "0001", "1", ["AccountNumbers.InvalidFormat"] },
        { "00001", "00000001-8", ["Agencies.InvalidFormat", "AccountNumbers.InvalidCheckDigit"] }
    };

    [Fact]
    public async Task CloseAccount_Should_ReturnOk_WithTheClosedStatus()
    {
        // Arrange
        await OpenAccountsAsync();

        // Act
        HttpResponseMessage response = await CloseAsync(SecondAccount);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        CloseDto? body = await response.Content.ReadFromJsonAsync<CloseDto>();
        body.ShouldNotBeNull();
        body.AccountId.ShouldNotBe(Guid.Empty);
        body.Status.ShouldBe("Closed");
        body.UpdatedAtUtc.ShouldNotBeNull();
        body.UpdatedAtUtc.Value.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public async Task CloseAccount_Should_ShowTheClosedStatusWithZeroBalance_InTheAccount()
    {
        // Arrange
        await OpenAccountsAsync();

        // Act
        await CloseAsync(SecondAccount);

        // Assert
        AccountDto account = await GetAccountAsync(SecondAccount);
        account.Status.ShouldBe("Closed");
        account.Balance.ShouldBe(0m);
        account.AvailableBalance.ShouldBe(0m);
    }

    [Fact]
    public async Task CloseAccount_Should_KeepTheMovementsAvailable()
    {
        // Arrange
        await OpenAccountsAsync();
        await CloseAsync(SecondAccount);

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync($"accounts/{SecondAccount}/movements");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<MovementsDto>())!.Movements.ShouldBeEmpty();
    }

    [Fact]
    public async Task CloseAccount_Should_ReturnUnprocessableEntity_WhenTheAccountHasBalance()
    {
        // Arrange
        await OpenAccountsAsync();
        await CreditAsync(FirstAccount, "CARGA-0001", 0.01m);

        // Act
        HttpResponseMessage response = await CloseAsync(FirstAccount);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await GetTitleAsync(response)).ShouldBe("Accounts.HasBalance");

        AccountDto account = await GetAccountAsync(FirstAccount);
        account.Status.ShouldBe("Active");
        account.Balance.ShouldBe(0.01m);
    }

    [Fact]
    public async Task CloseAccount_Should_CloseABlockedAccountWithoutBalance()
    {
        // Arrange
        await OpenAccountsAsync();
        await HttpClient.PostAsync($"backoffice/accounts/{SecondAccount}/block", null);

        // Act
        HttpResponseMessage response = await CloseAsync(SecondAccount);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await GetAccountAsync(SecondAccount)).Status.ShouldBe("Closed");
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnUnprocessableEntity_WhenTheAccountIsClosed()
    {
        // Arrange
        await OpenAccountsAsync();
        await CloseAsync(SecondAccount);

        // Act
        HttpResponseMessage response = await CreditAsync(SecondAccount, "CARGA-0004", 100.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await GetTitleAsync(response)).ShouldBe("Accounts.Closed");
        (await GetAccountAsync(SecondAccount)).Balance.ShouldBe(0m);
        (await CountMovementsAsync()).ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(ActionsOnAClosedAccount))]
    public async Task Action_Should_ReturnConflict_AndKeepTheAccountClosed_WhenTheAccountIsClosed(string action)
    {
        // Arrange
        await OpenAccountsAsync();
        await CloseAsync(SecondAccount);

        // Act
        HttpResponseMessage response = await HttpClient.PostAsync($"backoffice/accounts/{SecondAccount}/{action}", null);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Accounts.AlreadyClosed");
        (await GetAccountAsync(SecondAccount)).Status.ShouldBe("Closed");
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnConflict_AndNotOpenAnAccount_WhenTheDocumentBelongsToAClosedAccount()
    {
        // Arrange
        await OpenAccountsAsync();
        await CloseAsync(SecondAccount);

        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(JoaoDocument, "Joao Pereira");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Customers.DocumentAlreadyRegistered");
        (await WithDbContextAsync(dbContext => dbContext.Accounts.CountAsync())).ShouldBe(2);
    }

    [Fact]
    public async Task CloseAccount_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await OpenAccountsAsync();

        // Act
        HttpResponseMessage response = await CloseAsync("0001/00000099-0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory]
    [MemberData(nameof(MalformedAccounts))]
    public async Task CloseAccount_Should_ReturnBadRequest_WhenTheAccountIsMalformed(
        string agency,
        string accountNumber,
        string[] expectedCodes)
    {
        // Arrange
        await OpenAccountsAsync();

        // Act
        HttpResponseMessage response = await CloseAsync($"{agency}/{accountNumber}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldBe(expectedCodes, ignoreOrder: true);
        (await GetAccountAsync(SecondAccount)).Status.ShouldBe("Active");
    }

    private async Task OpenAccountsAsync()
    {
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await HttpClient.OpenAccountAsync(JoaoDocument, "Joao Pereira");
    }

    private Task<HttpResponseMessage> CloseAsync(string account) =>
        HttpClient.PostAsync($"backoffice/accounts/{account}/close", null);

    private Task<HttpResponseMessage> CreditAsync(string account, string identifier, decimal amount) =>
        HttpClient.PostAsJsonAsync($"backoffice/accounts/{account}/credits", new { identifier, amount });

    private async Task<AccountDto> GetAccountAsync(string account)
    {
        HttpResponseMessage response = await HttpClient.GetAsync($"accounts/{account}");

        return (await response.Content.ReadFromJsonAsync<AccountDto>())!;
    }

    private Task<int> CountMovementsAsync() =>
        WithDbContextAsync(dbContext => dbContext.Movements.CountAsync());
}
