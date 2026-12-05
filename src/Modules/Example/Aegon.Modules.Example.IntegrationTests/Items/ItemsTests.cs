using System.Net;
using System.Net.Http.Json;

namespace Aegon.Modules.Example.IntegrationTests.Items;

public sealed class ItemsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private sealed record ItemDto(Guid Id, string Name, string? Description, DateTime CreatedAtUtc);

    [Fact]
    public async Task CreateItem_Should_ReturnCreated_WithLocationHeader()
    {
        // Arrange
        var request = new { name = "Integration item", description = "Created by a test" };

        // Act
        HttpResponseMessage response = await HttpClient.PostAsJsonAsync("items", request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        Guid itemId = await response.Content.ReadFromJsonAsync<Guid>();
        itemId.ShouldNotBe(Guid.Empty);
        response.Headers.Location!.ToString().ShouldEndWith($"/items/{itemId}");
    }

    [Fact]
    public async Task CreateItem_Should_PersistItem_ThatCanBeRetrievedById()
    {
        // Arrange
        var request = new { name = "Persisted item", description = "Retrieved by a test" };
        HttpResponseMessage createResponse = await HttpClient.PostAsJsonAsync("items", request);
        createResponse.EnsureSuccessStatusCode();
        Guid itemId = await createResponse.Content.ReadFromJsonAsync<Guid>();

        // Act
        HttpResponseMessage getResponse = await HttpClient.GetAsync($"items/{itemId}");

        // Assert
        getResponse.EnsureSuccessStatusCode();

        ItemDto? item = await getResponse.Content.ReadFromJsonAsync<ItemDto>();
        item!.Id.ShouldBe(itemId);
        item.Name.ShouldBe("Persisted item");
        item.Description.ShouldBe("Retrieved by a test");
        item.CreatedAtUtc.ShouldBeLessThanOrEqualTo(DateTime.UtcNow);
    }

    [Fact]
    public async Task GetItem_Should_ReturnNotFound_WhenItemDoesNotExist()
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync($"items/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CreateItem_Should_ReturnBadRequest_WhenNameIsEmpty()
    {
        // Act
        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            "items",
            new { name = string.Empty, description = (string?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateItem_Should_ReturnBadRequest_WhenNameExceedsMaxLength()
    {
        // Act
        HttpResponseMessage response = await HttpClient.PostAsJsonAsync(
            "items",
            new { name = new string('a', 201), description = (string?)null });

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }
}
