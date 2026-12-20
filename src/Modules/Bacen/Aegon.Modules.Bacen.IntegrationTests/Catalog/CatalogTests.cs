using System.Net;
using System.Xml.Linq;

namespace Aegon.Modules.Bacen.IntegrationTests.Catalog;

public sealed class CatalogTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    [Theory]
    [InlineData("api/v1/in/catalog")]
    [InlineData("api/v1/out/catalog")]
    public async Task GetCatalog_ShouldListConfiguredMessageVersions(string route)
    {
        // Act
        HttpResponseMessage response = await IcomClient.GetAsync(route);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/xml");
        response.Content.Headers.ContentType.CharSet.ShouldBe("utf-8");

        XDocument catalog = XDocument.Parse(await response.Content.ReadAsStringAsync());
        catalog.Root!.Name.LocalName.ShouldBe("Catalog");
        catalog.Root.Elements("Message").Select(message => message.Value)
            .ShouldBe(["pacs.008.spi.1.16", "pacs.002.spi.1.18", "admi.002.spi.1.5"]);
    }

    [Theory]
    [InlineData("api/v1/in/catalog")]
    [InlineData("api/v1/out/catalog")]
    public async Task GetCatalog_ShouldNotAnswer_OnTheApiPort(string route)
    {
        // Act
        HttpResponseMessage response = await HttpClient.GetAsync(route);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
