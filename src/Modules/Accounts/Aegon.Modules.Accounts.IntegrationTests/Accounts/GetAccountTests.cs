using System.Net;
using System.Text.Json;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class GetAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string JoaoDocument = "52998224725";

    private sealed record GetAccountDto(
        Guid AccountId,
        string CustomerName,
        string? TradeName,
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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account.ShouldNotBeNull();
        account.AccountId.ShouldNotBe(Guid.Empty);
        account.CustomerName.ShouldBe("Maria Souza");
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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await HttpClient.OpenAccountAsync(JoaoDocument, "João Silva");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000002-7");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account.ShouldNotBeNull();
        account.CustomerName.ShouldBe("João Silva");
        account.Document.ShouldBe(JoaoDocument);
        account.AccountNumber.ShouldBe("00000002-7");
    }

    [Fact]
    public async Task GetAccount_Should_ReturnTheLegalNameTheTradeNameAndTheCnpj_WhenTheCustomerIsALegalEntity()
    {
        // Arrange
        await HttpClient.OpenAccountAsync("11222333000181", "Padaria Pão Quente Ltda", "Pão Quente");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account.ShouldNotBeNull();
        account.CustomerName.ShouldBe("Padaria Pão Quente Ltda");
        account.TradeName.ShouldBe("Pão Quente");
        account.Document.ShouldBe("11222333000181");
    }

    [Fact]
    public async Task GetAccount_Should_ReturnNoTradeName_WhenTheCustomerIsAnIndividual()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");

        // Assert
        GetAccountDto? account = await response.Content.ReadFromJsonAsync<GetAccountDto>();
        account!.TradeName.ShouldBeNull();
    }

    [Fact]
    public async Task GetAccount_Should_ReturnTheSameIdThatOpenAccountReturned()
    {
        // Arrange
        HttpResponseMessage opened = await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync($"accounts/{agency}/{accountNumber}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldBe(expectedErrorCodes, ignoreOrder: true);
    }
}
