using System.Net;
using Aegon.Modules.Accounts.Domain.Accounts;
using Aegon.Modules.Accounts.Domain.Common;
using Aegon.Modules.Accounts.IntegrationTests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class GetAccountMovementsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string JoaoDocument = "52998224725";
    private const string FirstAccountCredits = "backoffice/accounts/0001/00000001-9/credits";
    private const string FirstAccountMovements = "accounts/0001/00000001-9/movements";

    private sealed record MovementDto(
        string Type,
        decimal Amount,
        string Identifier,
        DateTime OccurredAtUtc,
        decimal BalanceAfter);

    private sealed record MovementsDto(List<MovementDto> Movements);

    public static TheoryData<string, string, string[]> MalformedAccounts => new()
    {
        { "0001", "00000001-8", ["AccountNumbers.InvalidCheckDigit"] },
        { "00001", "00000001-9", ["Agencies.InvalidFormat"] },
        { "0001", "1", ["AccountNumbers.InvalidFormat"] },
        { "00001", "00000001-8", ["Agencies.InvalidFormat", "AccountNumbers.InvalidCheckDigit"] }
    };

    [Fact]
    public async Task GetAccountMovements_Should_ReturnOk_WithTheCreditsNewestFirst()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await CreditAsync("CARGA-0001", 500.00m);
        await CreditAsync("CARGA-0002", 200.00m);

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync(FirstAccountMovements);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        MovementsDto? body = await response.Content.ReadFromJsonAsync<MovementsDto>();
        body.ShouldNotBeNull();
        body.Movements.Select(m => m.Identifier).ShouldBe(["CARGA-0002", "CARGA-0001"]);
        body.Movements.Select(m => m.Amount).ShouldBe([200.00m, 500.00m]);
        body.Movements.Select(m => m.BalanceAfter).ShouldBe([700.00m, 500.00m]);
        body.Movements.ShouldAllBe(m => m.Type == "Credit");
        body.Movements.ShouldAllBe(m => m.OccurredAtUtc.Kind == DateTimeKind.Utc);
    }

    [Fact]
    public async Task GetAccountMovements_Should_ShowARepeatedCreditOnlyOnce()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await CreditAsync("CARGA-0001", 500.00m);
        await CreditAsync("CARGA-0001", 500.00m);

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync(FirstAccountMovements);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        MovementsDto? body = await response.Content.ReadFromJsonAsync<MovementsDto>();
        body.ShouldNotBeNull();
        body.Movements.ShouldHaveSingleItem().Identifier.ShouldBe("CARGA-0001");
    }

    [Fact]
    public async Task GetAccountMovements_Should_ReturnAnEmptyList_WhenTheAccountHasNoMovements()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await HttpClient.OpenAccountAsync(JoaoDocument, "João Silva");
        await CreditAsync("CARGA-0001", 500.00m);

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000002-7/movements");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        MovementsDto? body = await response.Content.ReadFromJsonAsync<MovementsDto>();
        body.ShouldNotBeNull();
        body.Movements.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetAccountMovements_Should_LeaveOutMovementsOlderThanThirtyDays()
    {
        // Arrange
        await HttpClient.OpenAccountAsync(MariaDocument, "Maria Souza");
        await CreditWithDateAsync("CARGA-0001", 500.00m, DateTime.UtcNow.AddDays(-31));
        await CreditAsync("CARGA-0002", 200.00m);

        // Act
        HttpResponseMessage response = await HttpClient.GetAsync(FirstAccountMovements);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        MovementsDto? body = await response.Content.ReadFromJsonAsync<MovementsDto>();
        body.ShouldNotBeNull();
        MovementDto movement = body.Movements.ShouldHaveSingleItem();
        movement.Identifier.ShouldBe("CARGA-0002");
        movement.BalanceAfter.ShouldBe(700.00m);
    }

    [Fact]
    public async Task GetAccountMovements_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000099-0/movements");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetTitleAsync(response)).ShouldBe("Accounts.NotFound");
    }

    [Theory]
    [MemberData(nameof(MalformedAccounts))]
    public async Task GetAccountMovements_Should_ReturnBadRequest_WhenTheAccountIsMalformed(
        string agency,
        string accountNumber,
        string[] expectedCodes)
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync($"accounts/{agency}/{accountNumber}/movements");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldBe(expectedCodes, ignoreOrder: true);
    }

    private Task<HttpResponseMessage> CreditAsync(string identifier, decimal amount)
    {
        return HttpClient.PostAsJsonAsync(FirstAccountCredits, new { identifier, amount });
    }

    /// <summary>
    /// The credit endpoint always uses the current time, so an old movement is written straight to the database.
    /// </summary>
    private Task CreditWithDateAsync(string identifier, decimal amount, DateTime occurredAtUtc)
    {
        return WithDbContextAsync(async dbContext =>
        {
            Account account = await dbContext.Accounts.SingleAsync();

            dbContext.Movements.Add(account.Credit(identifier, Money.Create(amount).Value, occurredAtUtc).Value);
            await dbContext.SaveChangesAsync();
        });
    }
}
