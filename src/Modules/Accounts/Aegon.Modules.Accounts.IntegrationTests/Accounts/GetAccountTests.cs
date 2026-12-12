using System.Net;
using System.Text.Json;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class GetAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string JoaoDocument = "52998224725";

    private sealed record GetAccountDto(
        Guid AccountId,
        string HolderName,
        string Document,
        string Agency,
        string AccountNumber,
        string Type,
        string Status,
        decimal Balance,
        decimal AvailableBalance);

    public static TheoryData<string, string, string[]> MalformedAccounts => new()
    {
        { "0001", "00000001-8", ["AccountNumbers.InvalidCheckDigit"] },
        { "00001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "0001", "1", ["AccountNumbers.InvalidFormat"] },
        { "0001", "000000019", ["AccountNumbers.InvalidFormat"] },
        { "0001", "00000000-0", ["AccountNumbers.InvalidFormat"] },
        { "00001", "00000001-8", ["Agencies.InvalidFormat", "AccountNumbers.InvalidCheckDigit"] }
    };

    [Fact]
    public async Task GetAccount_Should_ReturnOk_WithZeroBalances_WhenAccountWasJustOpened()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account.ShouldNotBeNull();
        account.AccountId.ShouldNotBe(Guid.Empty);
        account.HolderName.ShouldBe("Maria Souza");
        account.Document.ShouldBe(MariaDocument);
        account.Agency.ShouldBe("0001");
        account.AccountNumber.ShouldBe("00000001-9");
        account.Type.ShouldBe("Payment");
        account.Status.ShouldBe("Active");
        account.Balance.ShouldBe(0m);
        account.AvailableBalance.ShouldBe(0m);
    }

    [Fact]
    public async Task GetAccount_Should_ReturnTheAccountThatWasRequested_WhenThereAreSeveralAccounts()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        await OpenAccountAsync(JoaoDocument, "João Silva");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000002-7");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account.ShouldNotBeNull();
        account.HolderName.ShouldBe("João Silva");
        account.Document.ShouldBe(JoaoDocument);
        account.AccountNumber.ShouldBe("00000002-7");
    }

    [Fact]
    public async Task GetAccount_Should_ReturnTheSameIdThatOpenAccountReturned()
    {
        // Arrange
        HttpResponseMessage opened = await OpenAccountAsync(MariaDocument, "Maria Souza");
        JsonElement openedBody = await opened.Content.ReadFromJsonAsync<JsonElement>();
        Guid openedAccountId = openedBody.GetProperty("accountId").GetGuid();

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");

        // Assert
        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account!.AccountId.ShouldBe(openedAccountId);
    }

    [Fact]
    public async Task GetAccount_Should_ReadTheBalancesFromTheDatabase()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        Account account = await WithDbContextAsync(dbContext => dbContext.Accounts.AsNoTracking().SingleAsync());

        // Assert
        account.Balance.ShouldBe(Money.Zero);
        account.ReservedAmount.ShouldBe(Money.Zero);
        account.AvailableBalance.ShouldBe(Money.Zero);
    }

    [Fact]
    public async Task GetAccount_Should_ReturnNotFound_WhenAccountWasNotOpened()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000099-0");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetTitleAsync(response)).ShouldBe("Accounts.NotFound");
    }

    [Fact]
    public async Task GetAccount_Should_ReturnNotFound_WhenThereAreNoAccounts()
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetTitleAsync(response)).ShouldBe("Accounts.NotFound");
    }

    [Fact]
    public async Task GetAccount_Should_ReturnNotFound_WhenAgencyIsWellFormedButIsNotTheDefault()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0002/00000001-9");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetTitleAsync(response)).ShouldBe("Accounts.NotFound");
    }

    [Theory]
    [MemberData(nameof(MalformedAccounts))]
    public async Task GetAccount_Should_ReturnBadRequest_WhenAgencyOrAccountIsMalformed(
        string agency,
        string accountNumber,
        string[] expectedErrorCodes)
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync($"accounts/{agency}/{accountNumber}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldBe(expectedErrorCodes, ignoreOrder: true);
    }

    private Task<HttpResponseMessage> OpenAccountAsync(string document, string name) =>
        HttpClient.PostAsJsonAsync("accounts", new { document, name, tradeName = (string?)null });

    private static async Task<string?> GetTitleAsync(HttpResponseMessage response)
    {
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        return problem.GetProperty("title").GetString();
    }

    private static async Task<string[]> GetErrorCodesAsync(HttpResponseMessage response)
    {
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();

        return problem.GetProperty("errors")
            .EnumerateArray()
            .Select(error => error.GetProperty("code").GetString()!)
            .ToArray();
    }
}
