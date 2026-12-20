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
}
