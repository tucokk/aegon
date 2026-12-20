using System.Xml.Linq;
using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Aegon.Modules.Bacen.UnitTests.Icom;

public sealed class IcomExceptionFilterTests
{
    [Fact]
    public async Task InvokeAsync_Should_AnswerProblemXml500_WhenTheEndpointThrows()
    {
        // Arrange
        var filter = new IcomExceptionFilter(NullLogger<IcomExceptionFilter>.Instance);
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
            Response = { Body = new MemoryStream() }
        };

        // Act
        object? result = await filter.InvokeAsync(
            new DefaultEndpointFilterInvocationContext(httpContext),
            _ => throw new InvalidOperationException("boom"));

        await ((IResult)result!).ExecuteAsync(httpContext);

        // Assert
        httpContext.Response.StatusCode.ShouldBe(StatusCodes.Status500InternalServerError);
        httpContext.Response.ContentType!.ShouldStartWith("application/problem+xml");

        httpContext.Response.Body.Position = 0;
        XDocument problem = XDocument.Load(httpContext.Response.Body);
        problem.Root!.Element(XName.Get("type", "urn:ietf:rfc:7807"))!.Value
            .ShouldBe("https://icom.pi.rsfn.net.br/api/v1/error/internal-server-error");
    }
}
