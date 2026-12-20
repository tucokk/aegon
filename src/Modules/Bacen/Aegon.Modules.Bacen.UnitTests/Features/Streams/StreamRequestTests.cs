using Aegon.Modules.Bacen.Features.Streams;
using Microsoft.AspNetCore.Http;

namespace Aegon.Modules.Bacen.UnitTests.Features.Streams;

public sealed class StreamRequestTests
{
    [Theory]
    [InlineData(null, false, 1)]
    [InlineData("application/xml", false, 1)]
    [InlineData("*/*", false, 1)]
    [InlineData("application/*", false, 1)]
    [InlineData("multipart/mixed", true, 10)]
    [InlineData("application/xml, multipart/mixed", true, 10)]
    public void TryParse_Should_ChooseTheAnswerFormatFromAccept(string? accept, bool multipart, int maxMessages)
    {
        // Arrange
        var context = new DefaultHttpContext();
        if (accept is not null)
        {
            context.Request.Headers.Accept = accept;
        }

        // Act
        bool parsed = StreamRequest.TryParse(context.Request, out StreamRequest request);

        // Assert
        parsed.ShouldBeTrue();
        request.Multipart.ShouldBe(multipart);
        request.MaxMessages.ShouldBe(maxMessages);
    }

    [Theory]
    [InlineData("application/json")]
    [InlineData("text/xml")]
    public void TryParse_Should_Fail_WhenNoAcceptedTypeIsSupported(string accept)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers.Accept = accept;

        // Act & Assert
        StreamRequest.TryParse(context.Request, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData("gzip", true)]
    [InlineData("gzip, deflate", true)]
    [InlineData("", false)]
    public void TryParse_Should_DetectGzip(string acceptEncoding, bool gzip)
    {
        // Arrange
        var context = new DefaultHttpContext();
        context.Request.Headers.AcceptEncoding = acceptEncoding;

        // Act
        StreamRequest.TryParse(context.Request, out StreamRequest request);

        // Assert
        request.Gzip.ShouldBe(gzip);
    }
}
