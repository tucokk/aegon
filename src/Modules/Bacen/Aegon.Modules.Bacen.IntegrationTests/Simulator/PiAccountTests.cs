using System.Net;
using System.Net.Http.Json;
using Aegon.Modules.Bacen.Domain.PiAccounts;

namespace Aegon.Modules.Bacen.IntegrationTests.Simulator;

public sealed class PiAccountTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string AccountIspb = "99999010";

    [Fact]
    public async Task Get_Should_ReturnTheBalances()
    {
        // Arrange
        await OpenAsync(500m);

        // Act
        HttpResponseMessage response = await IcomClient.GetAsync($"api/v1/simulator/pi-accounts/{AccountIspb}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Account account = (await response.Content.ReadFromJsonAsync<Account>())!;
        account.ShouldBe(new Account(AccountIspb, 500m, 0m, 500m, "Active"));
    }

    [Fact]
    public async Task Get_Should_Return404_WhenTheParticipantHasNoAccount()
    {
        // Act
        HttpResponseMessage response = await IcomClient.GetAsync($"api/v1/simulator/pi-accounts/{AccountIspb}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Deposit_Should_IncreaseTheBalance()
    {
        // Arrange
        await OpenAsync(500m);

        // Act
        HttpResponseMessage response = await IcomClient.PostAsJsonAsync($"api/v1/simulator/pi-accounts/{AccountIspb}/deposits", new { amount = 250.50m });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<Account>())!.Balance.ShouldBe(750.50m);
    }

    [Fact]
    public async Task Deposit_Should_Return400_WhenTheAmountIsNotPositive()
    {
        // Arrange
        await OpenAsync(500m);

        // Act
        HttpResponseMessage response = await IcomClient.PostAsJsonAsync($"api/v1/simulator/pi-accounts/{AccountIspb}/deposits", new { amount = 0m });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Deposit_Should_Return404_WhenTheParticipantHasNoAccount()
    {
        // Act
        HttpResponseMessage response = await IcomClient.PostAsJsonAsync($"api/v1/simulator/pi-accounts/{AccountIspb}/deposits", new { amount = 10m });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private Task OpenAsync(decimal balance) =>
        WithDbContextAsync(db =>
        {
            db.PiAccounts.Add(PiAccount.Open(Participant(AccountIspb), balance, active: true, DateTime.UtcNow));

            return db.SaveChangesAsync();
        });

    private sealed record Account(string Ispb, decimal Balance, decimal BlockedAmount, decimal AvailableBalance, string Status);
}
