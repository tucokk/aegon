namespace Aegon.Modules.Accounts.IntegrationTests.Fixtures;

internal static class AccountFixtures
{
    internal static Task<HttpResponseMessage> OpenAccountAsync(
        this HttpClient httpClient,
        string document,
        string name,
        string? tradeName = null)
    {
        return httpClient.PostAsJsonAsync("accounts", new { document, name, tradeName });
    }
}
