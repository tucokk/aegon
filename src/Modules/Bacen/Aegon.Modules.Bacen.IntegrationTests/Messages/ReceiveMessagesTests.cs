using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.IntegrationTests.Messages;

public sealed class ReceiveMessagesTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Route = "api/v1/in/99999010/msgs";
    private const string Message = """<Envelope xmlns="https://www.bcb.gov.br/pi/pacs.008/1.16"><AppHdr/></Envelope>""";

    [Fact]
    public async Task Post_Should_StoreTheMessageAndReturnItsResourceId()
    {
        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, Xml(Message));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        string resourceId = response.Headers.GetValues("PI-ResourceId").Single();
        ResourceId.IsValid(resourceId).ShouldBeTrue();

        InboundMessage stored = await WithDbContextAsync(db => db.InboundMessages.SingleAsync());
        stored.ResourceId.Value.ShouldBe(resourceId);
        stored.Ispb.Value.ShouldBe("99999010");
        Encoding.UTF8.GetString(stored.Content).ShouldBe(Message);
        stored.Status.ShouldBe(InboundMessageStatus.Received);
    }

    [Fact]
    public async Task Post_Should_StoreEachPart_WhenMultipart()
    {
        // Arrange
        using MultipartContent content = Multipart(Message, "<Envelope>2</Envelope>");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        string[] resourceIds = response.Headers.GetValues("PI-ResourceId").Single().Split(',');
        resourceIds.Length.ShouldBe(2);

        List<InboundMessage> stored = await WithDbContextAsync(db => db.InboundMessages.ToListAsync());
        stored.Select(m => m.ResourceId.Value).ShouldBe(resourceIds, ignoreOrder: true);
        stored.Select(m => Encoding.UTF8.GetString(m.Content))
            .ShouldBe([Message, "<Envelope>2</Envelope>"], ignoreOrder: true);
    }

    [Fact]
    public async Task Post_Should_ReturnANewResourceId_WhenTheSameMessageIsSentAgain()
    {
        // Act
        HttpResponseMessage first = await IcomClient.PostAsync(Route, Xml(Message));
        HttpResponseMessage second = await IcomClient.PostAsync(Route, Xml(Message));

        // Assert
        first.Headers.GetValues("PI-ResourceId").Single()
            .ShouldNotBe(second.Headers.GetValues("PI-ResourceId").Single());
        (await WithDbContextAsync(db => db.InboundMessages.CountAsync())).ShouldBe(2);
    }

    [Fact]
    public async Task Post_Should_StoreTheDecompressedMessage_WhenGzip()
    {
        // Arrange
        using var compressed = new MemoryStream();
        await using (var gzip = new GZipStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            await gzip.WriteAsync(Encoding.UTF8.GetBytes(Message));
        }

        var content = new ByteArrayContent(compressed.ToArray());
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");
        content.Headers.ContentEncoding.Add("gzip");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        InboundMessage stored = await WithDbContextAsync(db => db.InboundMessages.SingleAsync());
        Encoding.UTF8.GetString(stored.Content).ShouldBe(Message);
    }

    [Theory]
    [InlineData("application/xml")]
    [InlineData("application/json; charset=utf-8")]
    [InlineData("text/xml; charset=utf-8")]
    public async Task Post_Should_Return415_WhenTheContentTypeIsNotXmlUtf8(string contentType)
    {
        // Arrange
        var content = new StringContent(Message);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.UnsupportedMediaType, "unsupported-media-type");
    }

    [Fact]
    public async Task Post_Should_Return415_WhenTheContentEncodingIsNotGzip()
    {
        // Arrange
        StringContent content = Xml(Message);
        content.Headers.ContentEncoding.Add("br");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.UnsupportedMediaType, "unsupported-media-type");
    }

    [Fact]
    public async Task Post_Should_Return400Charset_WhenTheCharsetIsNotUtf8()
    {
        // Arrange
        var content = new ByteArrayContent(Encoding.Unicode.GetBytes(Message));
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-16");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "charset");
    }

    [Fact]
    public async Task Post_Should_Return415_WhenAPartIsNotXmlUtf8()
    {
        // Arrange
        using var content = new MultipartContent("mixed");
        content.Add(Xml(Message));
        content.Add(new StringContent("{}", Encoding.UTF8, "application/json"));

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.UnsupportedMediaType, "unsupported-media-type");
    }

    [Fact]
    public async Task Post_Should_Return400AndStoreNothing_WhenMoreThanTenMessages()
    {
        // Arrange
        using MultipartContent content = Multipart(Enumerable.Repeat(Message, InboundMessage.MaxPerRequest + 1).ToArray());

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "too-many-messages");
        (await WithDbContextAsync(db => db.InboundMessages.CountAsync())).ShouldBe(0);
    }

    [Fact]
    public async Task Post_Should_Return400_WhenTheMultipartIsMalformed()
    {
        // Arrange
        var content = new StringContent("--b\nContent-Type: application/xml; charset=utf-8\n\n<A/>\n--b--\n");
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/mixed; boundary=b");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "bad-request");
    }

    [Fact]
    public async Task Post_Should_Return400_WhenTheGzipIsMalformed()
    {
        // Arrange
        StringContent content = Xml(Message);
        content.Headers.ContentEncoding.Add("gzip");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "bad-request");
    }

    [Fact]
    public async Task Post_Should_Return400_WhenTheBodyIsEmpty()
    {
        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, Xml(string.Empty));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, "empty-content");
    }

    [Fact]
    public async Task Post_Should_Return413_WhenTheBodyIsTooLarge()
    {
        // Arrange
        string large = new('a', IntegrationTestWebAppFactory.MaxRequestBodySizeInBytes + 1);

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, Xml(large));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.RequestEntityTooLarge, "payload-too-large");
    }

    [Fact]
    public async Task Post_Should_Return413_WhenThePartsTogetherAreTooLarge()
    {
        // Arrange
        string half = new('a', IntegrationTestWebAppFactory.MaxRequestBodySizeInBytes / 2 + 1);
        using MultipartContent content = Multipart(half, half);

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.RequestEntityTooLarge, "payload-too-large");
        (await WithDbContextAsync(db => db.InboundMessages.CountAsync())).ShouldBe(0);
    }

    [Fact]
    public async Task Post_Should_AcceptTheCharsetInQuotes()
    {
        // Arrange
        var content = new StringContent(Message);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=\"utf-8\"");

        // Act
        HttpResponseMessage response = await IcomClient.PostAsync(Route, content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Post_Should_Return404_WhenTheIspbIsNotEightDigits()
    {
        // Act
        HttpResponseMessage response = await IcomClient.PostAsync("api/v1/in/9999901/msgs", Xml(Message));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task Put_Should_Return405_WithTheAllowedMethods()
    {
        // Act
        HttpResponseMessage response = await IcomClient.PutAsync(Route, Xml(Message));

        // Assert
        await ShouldBeProblemAsync(response, HttpStatusCode.MethodNotAllowed, "method-not-allowed");
        response.Content.Headers.Allow.ShouldContain("POST");
    }

    [Fact]
    public async Task Post_Should_NotAnswer_OnTheApiPort()
    {
        // Act
        HttpResponseMessage response = await HttpClient.PostAsync(Route, Xml(Message));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldNotBe("application/problem+xml");
    }

    private static StringContent Xml(string message)
    {
        var content = new StringContent(message);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/xml; charset=utf-8");

        return content;
    }

    private static MultipartContent Multipart(params string[] messages)
    {
        var content = new MultipartContent("mixed");
        foreach (string message in messages)
        {
            content.Add(Xml(message));
        }

        return content;
    }

    private static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string type)
    {
        response.StatusCode.ShouldBe(status);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+xml");
        (await GetProblemTypeAsync(response)).ShouldBe($"https://icom.pi.rsfn.net.br/api/v1/error/{type}");
    }
}
