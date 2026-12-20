using System.IO.Compression;
using System.Text;
using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Http;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, section 2.2.2.1: on output, each multipart part carries its own PI-ResourceId
internal sealed class StreamReadResult(StreamRead read, StreamRequest request) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        HttpResponse response = httpContext.Response;
        response.Headers["PI-Pull-Next"] = read.PullNext;

        if (read.Messages.Count == 0)
        {
            response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        byte[] body;
        if (request.Multipart)
        {
            string boundary = Guid.NewGuid().ToString("N");
            body = Multipart(boundary);
            response.ContentType = $"{IcomContentTypes.MultipartMixed}; boundary=\"{boundary}\"";
        }
        else
        {
            StreamMessage message = read.Messages[0];
            body = message.Content;
            response.Headers["PI-ResourceId"] = message.ResourceId;
            response.ContentType = IcomContentTypes.Xml;
        }

        if (request.Gzip)
        {
            body = Compress(body);
            response.Headers.ContentEncoding = "gzip";
        }

        response.StatusCode = StatusCodes.Status200OK;
        response.ContentLength = body.Length;
        await response.Body.WriteAsync(body, httpContext.RequestAborted);
    }

    private byte[] Multipart(string boundary)
    {
        using var body = new MemoryStream();

        foreach (StreamMessage message in read.Messages)
        {
            Write(body, $"--{boundary}\r\nContent-Type: {IcomContentTypes.Xml}\r\nPI-ResourceId: {message.ResourceId}\r\n\r\n");
            body.Write(message.Content);
            Write(body, "\r\n");
        }

        Write(body, $"--{boundary}--\r\n");

        return body.ToArray();
    }

    private static void Write(Stream stream, string text) => 
        stream.Write(Encoding.ASCII.GetBytes(text));

    private static byte[] Compress(byte[] content)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Fastest))
        {
            gzip.Write(content);
        }

        return compressed.ToArray();
    }
}
