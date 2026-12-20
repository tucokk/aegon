using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, sections 2.1.8 and 2.2.2.1
internal sealed record StreamRequest(bool Multipart, bool Gzip)
{
    public int MaxMessages => Multipart ? OutboundStream.MaxMessagesPerRead : 1;

    public static bool TryParse(HttpRequest request, out StreamRequest streamRequest)
    {
        bool gzip = request.Headers.AcceptEncoding.ToString().Contains("gzip", StringComparison.OrdinalIgnoreCase);
        StringValues accept = request.Headers.Accept;

        if (StringValues.IsNullOrEmpty(accept))
        {
            streamRequest = new StreamRequest(Multipart: false, gzip);
            return true;
        }

        IList<MediaTypeHeaderValue> mediaTypes = MediaTypeHeaderValue.TryParseList(accept, out IList<MediaTypeHeaderValue>? parsed)
            ? parsed
            : [];

        if (mediaTypes.Any(m => m.MediaType.Equals(IcomContentTypes.MultipartMixed, StringComparison.OrdinalIgnoreCase)))
        {
            streamRequest = new StreamRequest(Multipart: true, gzip);
            return true;
        }

        streamRequest = new StreamRequest(Multipart: false, gzip);

        return mediaTypes.Any(m =>
            m.MediaType.Equals("application/xml", StringComparison.OrdinalIgnoreCase) ||
            m.MediaType.Equals("application/*", StringComparison.OrdinalIgnoreCase) ||
            m.MediaType.Equals("*/*", StringComparison.OrdinalIgnoreCase));
    }
}
