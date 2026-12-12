using System.Net;
using System.Text.Json;
using Aegon.Modules.Accounts.Domain.Movements;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Accounts.IntegrationTests.Accounts;

public sealed class CreditAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string MariaDocument = "11144477735";
    private const string JoaoDocument = "52998224725";
    private const string FirstAccount = "backoffice/accounts/0001/00000001-9/credits";
    private const string SecondAccount = "backoffice/accounts/0001/00000002-7/credits";

    private sealed record CreditDto(
        Guid MovementId,
        string Identifier,
        decimal Amount,
        DateTime OccurredAtUtc,
        decimal BalanceAfter);

    // decimal is not a valid attribute argument, so the amounts come from TheoryData.
    public static TheoryData<decimal, string> InvalidAmounts => new()
    {
        { 0.00m, "Money.MustBePositive" },
        { -10.00m, "Money.MustBePositive" },
        { 10.001m, "Money.TooManyDecimalPlaces" }
    };

    [Fact]
    public async Task CreditAccount_Should_ReturnCreated_WithTheCreditData()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        CreditDto? credit = await response.Content.ReadFromJsonAsync<CreditDto>();
        credit.ShouldNotBeNull();
        credit.MovementId.ShouldNotBe(Guid.Empty);
        credit.Identifier.ShouldBe("CARGA-0001");
        credit.Amount.ShouldBe(500.00m);
        credit.BalanceAfter.ShouldBe(500.00m);
        credit.OccurredAtUtc.Kind.ShouldBe(DateTimeKind.Utc);
    }

    [Fact]
    public async Task CreditAccount_Should_ShowTheBalanceAndTheAvailableBalanceInTheAccount()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Assert
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");
        JsonElement account = await response.Content.ReadFromJsonAsync<JsonElement>();

        account.GetProperty("balance").GetDecimal().ShouldBe(500.00m);
        account.GetProperty("availableBalance").GetDecimal().ShouldBe(500.00m);
    }

    [Fact]
    public async Task CreditAccount_Should_PersistTheMovement()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);
        CreditDto? credit = await response.Content.ReadFromJsonAsync<CreditDto>();

        // Assert
        Movement movement = await WithDbContextAsync(dbContext =>
            dbContext.Movements.AsNoTracking().SingleAsync());

        movement.Id.ShouldBe(credit!.MovementId);
        movement.Type.ShouldBe(MovementType.Credit);
        movement.Identifier.ShouldBe("CARGA-0001");
        movement.Amount.Amount.ShouldBe(500.00m);
        movement.BalanceAfter.Amount.ShouldBe(500.00m);
    }

    [Fact]
    public async Task CreditAccount_Should_AccumulateTheBalance_WhenCreditedWithDifferentIdentifiers()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, "CARGA-0002", 200.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<CreditDto>())!.BalanceAfter.ShouldBe(700.00m);
        (await GetBalanceAsync()).ShouldBe(700.00m);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnTheOriginalCredit_WhenTheSameCreditIsRepeated()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        HttpResponseMessage first = await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);
        CreditDto? original = await first.Content.ReadFromJsonAsync<CreditDto>();

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        CreditDto? repeated = await response.Content.ReadFromJsonAsync<CreditDto>();
        repeated.ShouldNotBeNull();
        repeated.MovementId.ShouldBe(original!.MovementId);
        repeated.Identifier.ShouldBe(original.Identifier);
        repeated.Amount.ShouldBe(original.Amount);
        repeated.BalanceAfter.ShouldBe(original.BalanceAfter);

        // The first response carries the clock's 100 ns ticks, while the repeat is read back from PostgreSQL,
        // which keeps microseconds, so the dates are compared with a tolerance.
        repeated.OccurredAtUtc.ShouldBe(original.OccurredAtUtc, TimeSpan.FromMilliseconds(1));
    }

    [Fact]
    public async Task CreditAccount_Should_KeepTheBalance_WhenTheSameCreditIsRepeated()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Act
        await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Assert
        (await GetBalanceAsync()).ShouldBe(500.00m);
        (await CountMovementsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnConflict_WhenTheIdentifierWasUsedWithADifferentAmount()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, "CARGA-0001", 300.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await GetTitleAsync(response)).ShouldBe("Movements.IdentifierAlreadyUsed");
        (await GetBalanceAsync()).ShouldBe(500.00m);
        (await CountMovementsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task CreditAccount_Should_AcceptTheSameIdentifier_WhenItBelongsToAnotherAccount()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        await OpenAccountAsync(JoaoDocument, "João Silva");
        await CreditAsync(FirstAccount, "CARGA-0001", 500.00m);

        // Act
        HttpResponseMessage response = await CreditAsync(SecondAccount, "CARGA-0001", 300.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.Content.ReadFromJsonAsync<CreditDto>())!.BalanceAfter.ShouldBe(300.00m);
        (await CountMovementsAsync()).ShouldBe(2);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public async Task CreditAccount_Should_ReturnBadRequest_WhenTheAmountIsInvalid(
        decimal amount,
        string expectedErrorCode)
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, "CARGA-0001", amount);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain(expectedErrorCode);
        (await GetBalanceAsync()).ShouldBe(0m);
        (await CountMovementsAsync()).ShouldBe(0);
    }

    [Theory]
    [InlineData("", "Movements.IdentifierRequired")]
    [InlineData("   ", "Movements.IdentifierRequired")]
    public async Task CreditAccount_Should_ReturnBadRequest_WhenTheIdentifierIsEmpty(
        string identifier,
        string expectedErrorCode)
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(FirstAccount, identifier, 500.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain(expectedErrorCode);
        (await CountMovementsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnBadRequest_WhenTheIdentifierIsTooLong()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(
            FirstAccount,
            new string('i', Movement.MaxIdentifierLength + 1),
            500.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain("Movements.IdentifierTooLong");
        (await CountMovementsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnNotFound_WhenTheAccountDoesNotExist()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(
            "backoffice/accounts/0001/00000099-0/credits",
            "CARGA-0001",
            500.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await GetTitleAsync(response)).ShouldBe("Accounts.NotFound");
        (await CountMovementsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task CreditAccount_Should_ReturnBadRequest_WhenTheAccountNumberIsMalformed()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");

        // Act
        HttpResponseMessage response = await CreditAsync(
            "backoffice/accounts/0001/00000001-8/credits",
            "CARGA-0001",
            500.00m);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await GetErrorCodesAsync(response)).ShouldContain("AccountNumbers.InvalidCheckDigit");
        (await CountMovementsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task CreditAccount_Should_NeverLoseACredit_WhenCreditsRunAtTheSameTime()
    {
        // Arrange
        await OpenAccountAsync(MariaDocument, "Maria Souza");
        const int attempts = 8;
        const decimal amount = 10.00m;

        // Act
        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable.Range(1, attempts).Select(i => CreditAsync(FirstAccount, $"CARGA-{i:0000}", amount)));

        // Assert: a credit either succeeds (201) or loses the race (409), and the balance only counts the successes.
        responses.ShouldAllBe(r => r.StatusCode == HttpStatusCode.Created || r.StatusCode == HttpStatusCode.Conflict);

        HttpResponseMessage[] succeeded = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToArray();
        succeeded.ShouldNotBeEmpty();

        (await GetBalanceAsync()).ShouldBe(succeeded.Length * amount);
        (await CountMovementsAsync()).ShouldBe(succeeded.Length);

        decimal[] balancesAfter = await Task.WhenAll(
            succeeded.Select(async r => (await r.Content.ReadFromJsonAsync<CreditDto>())!.BalanceAfter));
        balancesAfter.Distinct().Count().ShouldBe(succeeded.Length);
    }

    private Task<HttpResponseMessage> OpenAccountAsync(string document, string name) =>
        HttpClient.PostAsJsonAsync("accounts", new { document, name, tradeName = (string?)null });

    private Task<HttpResponseMessage> CreditAsync(string url, string identifier, decimal amount) =>
        HttpClient.PostAsJsonAsync(url, new { identifier, amount });

    private async Task<decimal> GetBalanceAsync()
    {
        HttpResponseMessage response = await HttpClient.GetAsync("accounts/0001/00000001-9");
        JsonElement account = await response.Content.ReadFromJsonAsync<JsonElement>();

        return account.GetProperty("balance").GetDecimal();
    }

    private Task<int> CountMovementsAsync() =>
        WithDbContextAsync(dbContext => dbContext.Movements.CountAsync());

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
