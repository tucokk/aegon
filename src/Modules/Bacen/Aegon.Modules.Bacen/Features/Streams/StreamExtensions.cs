using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Aegon.Modules.Bacen.Features.Streams;

internal static class StreamExtensions
{
    public static RouteHandlerBuilder ProducesStreamRead(this RouteHandlerBuilder builder) =>
        builder
            .Produces(StatusCodes.Status200OK, contentType: IcomContentTypes.Xml)
            .Produces(StatusCodes.Status200OK, contentType: IcomContentTypes.MultipartMixed)
            .Produces(StatusCodes.Status204NoContent);
}
