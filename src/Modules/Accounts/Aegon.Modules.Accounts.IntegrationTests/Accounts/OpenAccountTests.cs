using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class OpenAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";

    private sealed record OpenAccountDto(
        Guid AccountId,
        Guid CustomerId,
        string CustomerName,
        string Document,
        string Agency,
        string AccountNumber,
        string Type,
        string Status);

    [Fact]
    public async Task OpenAccount_Should_ReturnCreated_WithTheAccountData()
    {
        // Act
        HttpResponseMessage response = await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();
        account.ShouldNotBeNull();
        account.CustomerName.ShouldBe("Maria Souza");
        account.Document.ShouldBe(MariaDocument);
        account.Agency.ShouldBe("0001");
        account.AccountNumber.ShouldBe("00000001-9");
        account.Type.ShouldBe("Payment");
        account.Status.ShouldBe("Active");
    }

    [Fact]
    public async Task OpenAccount_Should_PersistTheCustomerAndTheAccount()
    {
        // Act
        HttpResponseMessage response = await OpenAccountAsync(MariaDocument, "Maria Souza");
        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();

        // Assert
        (int customers, int accounts) = await WithDbContextAsync(async dbContext => (
            await dbContext.Customers.CountAsync(c => c.Id == account!.CustomerId),
            await dbContext.Accounts.CountAsync(a => a.Id == account!.AccountId && a.CustomerId == account.CustomerId)));

        customers.ShouldBe(1);
        accounts.ShouldBe(1);
    }

    [Fact]
    public async Task OpenAccount_Should_OpenTheNextAccountNumber_WhenAnotherAccountIsOpened()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await OpenAccountAsync("52998224725", "João Silva");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();
        account!.AccountNumber.ShouldBe("00000002-7");
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnConflict_WhenDocumentAlreadyHasAnAccount()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await OpenAccountAsync(MariaDocument, "Another Person");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Customers.DocumentAlreadyRegistered");

        (int customers, int accounts) = await CountAsync();
        customers.ShouldBe(1);
        accounts.ShouldBe(1);
    }

    [Theory]
    [InlineData("11144477736")] // wrong check digit
    [InlineData("1114447773")] // too short
    [InlineData("11111111111")] // repeated digits
    public async Task OpenAccount_Should_ReturnBadRequest_WhenDocumentIsInvalid(string document)
    {
        // Act
        HttpResponseMessage response = await OpenAccountAsync(document, "Maria Souza");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain("Documents.InvalidFormat");

        (int customers, int accounts) = await CountAsync();
        customers.ShouldBe(0);
        accounts.ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(InvalidNames))]
    public async Task OpenAccount_Should_ReturnBadRequest_WhenNameOrTradeNameIsInvalid(
        string name,
        string? tradeName,
        string expectedErrorCode)
    {
        // Act
        HttpResponseMessage response = await OpenAccountAsync(MariaDocument, name, tradeName);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain(expectedErrorCode);

        (int customers, int accounts) = await CountAsync();
        customers.ShouldBe(0);
        accounts.ShouldBe(0);
    }

    public static TheoryData<string, string?, string> InvalidNames => new()
    {
        { string.Empty, null, "Customers.NameRequired" },
        { new string('n', 141), null, "Customers.NameTooLong" },
        { "Maria Souza", "Mercadinho", "Customers.TradeNameNotAllowed" }
    };

    private Task<HttpResponseMessage> OpenAccountAsync(string document, string name, string? tradeName = null) =>
        HttpClient.PostAsJsonAsync("accounts", new { document, name, tradeName });

    private Task<(int Customers, int Accounts)> CountAsync() =>
        WithDbContextAsync(async dbContext => (
            await dbContext.Customers.CountAsync(),
            await dbContext.Accounts.CountAsync()));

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
