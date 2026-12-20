using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Features.Messages.ReceiveMessages;
using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Http;

namespace Aegon.Modules.Bacen.UnitTests.Features.Messages;

public sealed class InboundRequestReaderTests
{
    [Fact]
    public async Task ReadAsync_Should_Fail_WhenThereIsNoContentLengthNorChunked()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.ContentType = "application/xml; charset=utf-8";
        context.Request.Body = new MemoryStream("<A/>"u8.ToArray());

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(
            context.Request,
            maxBodySizeInBytes: 1024,
            CancellationToken.None);

        // Assert
        result.Error.ShouldBe(IcomErrors.LengthRequired);
    }

    [Fact]
    public async Task ReadAsync_Should_ReadTheBody_WhenChunked()
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.ContentType = "application/xml; charset=utf-8";
        context.Request.Headers.TransferEncoding = "chunked";
        context.Request.Body = new MemoryStream("<A/>"u8.ToArray());

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(
            context.Request,
            maxBodySizeInBytes: 1024,
            CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Single().ShouldBe("<A/>"u8.ToArray());
    }

    [Fact]
    public async Task ReadAsync_Should_Fail_WhenTheChunkedBodyIsTooLarge()
    {
        // Arrange
        HttpRequest request = ChunkedRequest("application/xml; charset=utf-8", new string('a', 2048));

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(request, 1024, CancellationToken.None);

        // Assert
        result.Error.ShouldBe(IcomErrors.PayloadTooLarge);
    }

    [Fact]
    public async Task ReadAsync_Should_Fail_WhenTheMultipartHasNoBoundary()
    {
        // Arrange
        HttpRequest request = ChunkedRequest("multipart/mixed", "<A/>");

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(request, 1024, CancellationToken.None);

        // Assert
        result.Error.ShouldBe(IcomErrors.BadRequest);
    }

    [Fact]
    public async Task ReadAsync_Should_Fail_WhenAPartHasNoContentType()
    {
        // Arrange
        HttpRequest request = ChunkedRequest("multipart/mixed; boundary=b", "--b\r\n\r\n<A/>\r\n--b--\r\n");

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(request, 1024, CancellationToken.None);

        // Assert
        result.Error.ShouldBe(IcomErrors.UnsupportedMediaType);
    }

    [Fact]
    public async Task ReadAsync_Should_Fail_WhenAPartIsEmpty()
    {
        // Arrange
        HttpRequest request = ChunkedRequest(
            "multipart/mixed; boundary=b",
            "--b\r\nContent-Type: application/xml; charset=utf-8\r\n\r\n\r\n--b--\r\n");

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(request, 1024, CancellationToken.None);

        // Assert
        result.Error.ShouldBe(IcomErrors.EmptyContent);
    }

    [Fact]
    public async Task ReadAsync_Should_Fail_WhenTheContentTypeIsMissing()
    {
        // Arrange
        HttpRequest request = ChunkedRequest(null, "<A/>");

        // Act
        Result<IReadOnlyList<byte[]>> result = await InboundRequestReader.ReadAsync(request, 1024, CancellationToken.None);

        // Assert
        result.Error.ShouldBe(IcomErrors.UnsupportedMediaType);
    }

    private static HttpRequest ChunkedRequest(string? contentType, string body)
    {
        var context = new DefaultHttpContext();
        context.Request.ContentType = contentType;
        context.Request.Headers.TransferEncoding = "chunked";
        context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body));

        return context.Request;
    }
}
