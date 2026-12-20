using System.IO.Compression;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace Aegon.Modules.Bacen.Features.Messages.ReceiveMessages;

// Manual das Interfaces de Comunicação 1.12, sections 2.1.2 to 2.1.5 and 2.2.1.1
internal static class InboundRequestReader
{
    public static async Task<Result<IReadOnlyList<byte[]>>> ReadAsync(
        HttpRequest request,
        long maxBodySizeInBytes,
        CancellationToken cancellationToken)
    {
        if (request.ContentLength is null && !IsChunked(request))
        {
            return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.LengthRequired);
        }

        if (request.ContentLength > maxBodySizeInBytes)
        {
            return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.PayloadTooLarge);
        }

        if (!TryOpenBody(request, out Stream body))
        {
            return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.UnsupportedMediaType);
        }

        await using (body)
        {
            try
            {
                return await ReadBodyAsync(request, body, maxBodySizeInBytes, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException)
            {
                // Malformed multipart or gzip
                return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.BadRequest);
            }
        }
    }

    private static async Task<Result<IReadOnlyList<byte[]>>> ReadBodyAsync(
        HttpRequest request,
        Stream body,
        long maxBodySizeInBytes,
        CancellationToken cancellationToken)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out MediaTypeHeaderValue? contentType))
        {
            return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.UnsupportedMediaType);
        }

        if (contentType.MediaType.Equals(IcomContentTypes.MultipartMixed, StringComparison.OrdinalIgnoreCase))
        {
            return await ReadMultipartAsync(contentType, body, maxBodySizeInBytes, cancellationToken);
        }

        Error? error = CheckXmlContentType(contentType);
        if (error is not null)
        {
            return Result.Failure<IReadOnlyList<byte[]>>(error);
        }

        Result<byte[]> message = await ReadMessageAsync(body, maxBodySizeInBytes, cancellationToken);

        return message.IsSuccess
            ? new List<byte[]> { message.Value }
            : Result.Failure<IReadOnlyList<byte[]>>(message.Error);
    }

    private static async Task<Result<IReadOnlyList<byte[]>>> ReadMultipartAsync(
        MediaTypeHeaderValue contentType,
        Stream body,
        long maxBodySizeInBytes,
        CancellationToken cancellationToken)
    {
        string boundary = HeaderUtilities.RemoveQuotes(contentType.Boundary).Value ?? string.Empty;
        if (boundary.Length == 0)
        {
            return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.BadRequest);
        }

        var reader = new MultipartReader(boundary, body);
        var messages = new List<byte[]>();
        long totalSize = 0;

        while (await reader.ReadNextSectionAsync(cancellationToken) is { } section)
        {
            if (messages.Count == InboundMessage.MaxPerRequest)
            {
                return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.TooManyMessages);
            }

            if (!MediaTypeHeaderValue.TryParse(section.ContentType, out MediaTypeHeaderValue? sectionType))
            {
                return Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.UnsupportedMediaType);
            }

            Error? error = CheckXmlContentType(sectionType);
            if (error is not null)
            {
                return Result.Failure<IReadOnlyList<byte[]>>(error);
            }

            // The limit applies to the whole decompressed body, not to each part
            Result<byte[]> message = await ReadMessageAsync(section.Body, maxBodySizeInBytes - totalSize, cancellationToken);
            if (message.IsFailure)
            {
                return Result.Failure<IReadOnlyList<byte[]>>(message.Error);
            }

            messages.Add(message.Value);
            totalSize += message.Value.Length;
        }

        return messages.Count == 0
            ? Result.Failure<IReadOnlyList<byte[]>>(IcomErrors.EmptyContent)
            : messages;
    }

    private static Error? CheckXmlContentType(MediaTypeHeaderValue contentType)
    {
        if (!contentType.MediaType.Equals("application/xml", StringComparison.OrdinalIgnoreCase) ||
            !contentType.Charset.HasValue)
        {
            return IcomErrors.UnsupportedMediaType;
        }

        return HeaderUtilities.RemoveQuotes(contentType.Charset).Equals("utf-8", StringComparison.OrdinalIgnoreCase)
            ? null
            : IcomErrors.Charset;
    }

    private static async Task<Result<byte[]>> ReadMessageAsync(
        Stream stream,
        long maxBodySizeInBytes,
        CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        byte[] buffer = new byte[81920];
        int read;

        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (content.Length + read > maxBodySizeInBytes)
            {
                return Result.Failure<byte[]>(IcomErrors.PayloadTooLarge);
            }

            content.Write(buffer, 0, read);
        }

        return content.Length == 0
            ? Result.Failure<byte[]>(IcomErrors.EmptyContent)
            : content.ToArray();
    }

    private static bool TryOpenBody(HttpRequest request, out Stream body)
    {
        string encoding = request.Headers.ContentEncoding.ToString();

        if (encoding.Length == 0 || encoding.Equals("identity", StringComparison.OrdinalIgnoreCase))
        {
            body = request.Body;
            return true;
        }

        if (encoding.Equals("gzip", StringComparison.OrdinalIgnoreCase))
        {
            body = new GZipStream(request.Body, CompressionMode.Decompress, leaveOpen: true);
            return true;
        }

        body = Stream.Null;
        return false;
    }

    private static bool IsChunked(HttpRequest request) =>
        request.Headers.TransferEncoding.ToString().Contains("chunked", StringComparison.OrdinalIgnoreCase);
}
