using System.Net;
using System.Text.Json;

namespace Aegon.Modules.Bacen.IntegrationTests.OpenApi;

public sealed class OpenApiTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Fact]
    public async Task BacenDocument_Should_ListOnlyTheIcomAndSimulatorRoutes()
    {
        // Act
        JsonElement document = await GetDocumentAsync("bacen");

        // Assert
        document.GetProperty("info").GetProperty("title").GetString().ShouldBe("Bacen (ICOM simulada)");
        document.GetProperty("servers")[0].GetProperty("url").GetString()
            .ShouldBe($"http://localhost:{IntegrationTestWebAppFactory.IcomPort}");

        document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ShouldBe(
            [
                "/api/v1/in/catalog",
                "/api/v1/out/catalog",
                "/api/v1/in/{ispb}/msgs",
                "/api/v1/out/{ispb}/stream/start",
                "/api/v1/out/{ispb}/stream/{pullToken}",
                "/api/v1/simulator/out/{ispb}/msgs",
                "/api/v1/simulator/pi-accounts/{ispb}",
                "/api/v1/simulator/pi-accounts/{ispb}/deposits",
                "/api/v1/simulator/psp/payments"
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task BacenDocument_Should_DescribeTheMessageBodies()
    {
        // Act
        JsonElement document = await GetDocumentAsync("bacen");

        // Assert
        JsonElement content = document.GetProperty("paths").GetProperty("/api/v1/in/{ispb}/msgs")
            .GetProperty("post").GetProperty("requestBody").GetProperty("content");

        content.EnumerateObject().Select(c => c.Name)
            .ShouldBe(["application/xml; charset=utf-8", "multipart/mixed"], ignoreOrder: true);
    }

    [Fact]
    public async Task ApiDocument_Should_NotListTheIcomRoutes()
    {
        // Act
        JsonElement document = await GetDocumentAsync("v1");

        // Assert
        document.GetProperty("paths").EnumerateObject()
            .ShouldNotContain(p => p.Name.StartsWith("/api/v1/in") || p.Name.StartsWith("/api/v1/out"));
    }

    private async Task<JsonElement> GetDocumentAsync(string name)
    {
        HttpResponseMessage response = await HttpClient.GetAsync($"openapi/{name}.json");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
    }
}
