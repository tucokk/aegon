using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.IntegrationTests.Simulator;

public sealed class EnqueueOutboundMessagesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Route = "api/v1/simulator/out/99999010/msgs";

    [Fact]
    public async Task Post_Should_PutTheMessagesOnTheOutputStream()
    {
        // Arrange
        using var content = new MultipartContent("mixed");
        content.Add(Xml("<A/>"));
        content.Add(Xml("<B/>"));

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        string[] resourceIds = response.Headers.GetValues("PI-ResourceId").Single().Split(',');

        List<OutboundMessage> stored = await WithDbContextAsync(db => db.OutboundMessages.AsNoTracking().ToListAsync());
        stored.Select(m => m.ResourceId.Value).ShouldBe(resourceIds, ignoreOrder: true);
        stored.ShouldAllBe(m => m.Ispb.Value == "99999010" && m.Status == OutboundMessageStatus.Pending);
        stored.Select(m => Encoding.UTF8.GetString(m.Content)).ShouldBe(["<A/>", "<B/>"], ignoreOrder: true);
    }

    [Fact]
    public async Task Post_Should_Return415_WhenTheContentTypeIsNotXmlUtf8()
    {
        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, new StringContent("{}", Encoding.UTF8, "application/json"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
    }

    private static StringContent Xml(string message)
    {
        var content = new StringContent(message);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");

        return content;
    }
}
