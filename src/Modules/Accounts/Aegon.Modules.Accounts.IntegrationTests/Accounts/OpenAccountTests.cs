using System.Net;
using System.Text.Json;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.Domain.Customers;
using Aegon.Modules.Accounts.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class OpenAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string PadariaCnpj = "11222333000181";
    private const string PadariaName = "Padaria Pão Quente Ltda";

    private sealed record OpenAccountDto(
        Guid AccountId,
        Guid CustomerId,
        string CustomerName,
        string? TradeName,
        string Document,
        string Agency,
        string AccountNumber,
        string Type,
        string Status);

    [Fact]
    public async Task OpenAccount_Should_ReturnCreated_WithTheAccountData()
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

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
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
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
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync("52998224725", "João Silva");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();
        account!.AccountNumber.ShouldBe("00000002-7");
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnConflict_WhenDocumentAlreadyHasAnAccount()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(MariaDocument, "Another Person");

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
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(document, "Maria Souza");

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
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(MariaDocument, name, tradeName);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain(expectedErrorCode);

        (int customers, int accounts) = await CountAsync();
        customers.ShouldBe(0);
        accounts.ShouldBe(0);
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnCreated_WithTheLegalNameAndTheTradeName_WhenTheCustomerIsALegalEntity()
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(PadariaCnpj, PadariaName, "Pão Quente");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();
        account.ShouldNotBeNull();
        account.CustomerName.ShouldBe(PadariaName);
        account.TradeName.ShouldBe("Pão Quente");
        account.Document.ShouldBe(PadariaCnpj);
        account.Agency.ShouldBe("0001");
        account.AccountNumber.ShouldBe("00000001-9");
        account.Status.ShouldBe("Active");
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnCreated_WithoutTheTradeName_WhenItIsNotInformed()
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(
            "11444777000161",
            "Oficina Rápida Ltda");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();
        account.ShouldNotBeNull();
        account.CustomerName.ShouldBe("Oficina Rápida Ltda");
        account.TradeName.ShouldBeNull();
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnCreated_WhenTheCnpjIsAlphanumeric()
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync("12ABC34501DE35", "Alfa Comércio Ltda");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();
        account!.Document.ShouldBe("12ABC34501DE35");
    }

    [Fact]
    public async Task OpenAccount_Should_PersistTheTradeNameAndTheCnpj()
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(PadariaCnpj, PadariaName, "  Pão Quente  ");
        OpenAccountDto? account = await response.Content.ReadFromJsonAsync<OpenAccountDto>();

        // Assert
        Customer customer = await WithDbContextAsync(dbContext =>
            dbContext.Customers.AsNoTracking().SingleAsync(c => c.Id == account!.CustomerId));

        customer.Document.Value.ShouldBe(PadariaCnpj);
        customer.Document.Type.ShouldBe(DocumentType.Cnpj);
        customer.Name.ShouldBe(PadariaName);
        customer.TradeName.ShouldBe("Pão Quente");
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnConflict_AndNotOpenAnAccount_WhenTheCnpjAlreadyHasAnAccount()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(PadariaCnpj, PadariaName, "Pão Quente");

        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(PadariaCnpj, "Outra Empresa Ltda");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Customers.DocumentAlreadyRegistered");

        (int customers, int accounts) = await CountAsync();
        customers.ShouldBe(1);
        accounts.ShouldBe(1);
    }

    [Theory]
    [InlineData("11222333000182")] // wrong check digit
    [InlineData("1122233300018")] // 13 characters
    [InlineData("12abc34501de35")] // lowercase letters
    public async Task OpenAccount_Should_ReturnBadRequest_WhenTheCnpjIsInvalid(string cnpj)
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(cnpj, PadariaName);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain("Documents.InvalidFormat");

        (int customers, int accounts) = await CountAsync();
        customers.ShouldBe(0);
        accounts.ShouldBe(0);
    }

    [Fact]
    public async Task OpenAccount_Should_ReturnBadRequest_WhenTheTradeNameOfTheLegalEntityIsTooLong()
    {
        // Act
        HttpResponseMessage response = await HttpClient.OpenAccountAsync(
            PadariaCnpj,
            PadariaName,
            new string('t', 141));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain("Customers.TradeNameTooLong");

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

    private Task<(int Customers, int Accounts)> CountAsync() =>
        WithDbContextAsync(async dbContext => (
            await dbContext.Customers.CountAsync(),
            await dbContext.Accounts.CountAsync()));
}
