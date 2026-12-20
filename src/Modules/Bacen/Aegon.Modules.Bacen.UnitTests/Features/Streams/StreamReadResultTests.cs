using System.Text;
using Aegon.Modules.Bacen.Features.Streams;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Aegon.Modules.Bacen.UnitTests.Features.Streams;

public sealed class StreamReadResultTests
{
    private const string ResourceId = "UEkBbgR78VqKK/uvuq9O0r9bqXyBH9Ur";

    [Fact]
    public async Task ExecuteAsync_Should_Answer204WithPullNext_WhenThereIsNoMessage()
    {
        // Act
        HttpContext context = await ExecuteAsync([], multipart: false);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status204NoContent);
        context.Response.Headers["PI-Pull-Next"].ToString().ShouldBe("/api/v1/out/99999010/stream/abc");
    }

    [Fact]
    public async Task ExecuteAsync_Should_PutTheResourceIdInEachPart_WhenMultipart()
    {
        // Act
        HttpContext context = await ExecuteAsync(
            [new StreamMessage(ResourceId, "<A/>"u8.ToArray()), new StreamMessage("dTkENva+UQ6gnwMrojr1NLxC/3Ot32bd", "<B/>"u8.ToArray())],
            multipart: true);

        // Assert
        context.Response.StatusCode.ShouldBe(StatusCodes.Status200OK);
        context.Response.Headers.ContainsKey("PI-ResourceId").ShouldBeFalse();
        context.Response.ContentType!.ShouldStartWith("multipart/mixed; boundary=");

        string body = Body(context);
        body.ShouldContain($"Content-Type: application/xml; charset=utf-8\r\nPI-ResourceId: {ResourceId}\r\n\r\n<A/>\r\n");
        body.ShouldContain("PI-ResourceId: dTkENva+UQ6gnwMrojr1NLxC/3Ot32bd\r\n\r\n<B/>\r\n");
        body.ShouldEndWith("--\r\n");
    }

    [Fact]
    public async Task ExecuteAsync_Should_PutTheResourceIdInTheHeader_WhenSingle()
    {
        // Act
        HttpContext context = await ExecuteAsync([new StreamMessage(ResourceId, "<A/>"u8.ToArray())], multipart: false);

        // Assert
        context.Response.Headers["PI-ResourceId"].ToString().ShouldBe(ResourceId);
        context.Response.ContentType.ShouldBe("application/xml; charset=utf-8");
        Body(context).ShouldBe("<A/>");
    }

    private static async Task<HttpContext> ExecuteAsync(StreamMessage[] messages, bool multipart)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().BuildServiceProvider(),
            Response = { Body = new MemoryStream() }
        };

        var result = new StreamReadResult(
            new StreamRead("99999010", "abc", messages),
            new StreamRequest(multipart, Gzip: false));

        await result.ExecuteAsync(context);

        return context;
    }

    private static string Body(HttpContext context) =>
        Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());
}
