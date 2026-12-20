using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Icom;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.Features.Streams;

internal static class StreamExtensions
{
    // A closed or idle stream is a removed resource: 410, as in the manual's table (section 2.1.1)
    public static async Task<Result<OutboundStream>> FindOpenStreamAsync(
        this BacenDbContext dbContext,
        string ispb,
        string pullToken,
        DateTime utcNow,
        TimeSpan idleTimeout,
        CancellationToken cancellationToken)
    {
        OutboundStream? stream = await dbContext.OutboundStreams.SingleOrDefaultAsync(
            s => s.Ispb == ispb && (s.CurrentToken == pullToken || s.PreviousToken == pullToken),
            cancellationToken);

        if (stream is null)
        {
            return IcomErrors.NotFound;
        }

        return stream.IsOpen(utcNow, idleTimeout) ? stream : IcomErrors.Gone;
    }

    public static RouteHandlerBuilder ProducesStreamRead(this RouteHandlerBuilder builder) =>
        builder
            .Produces(StatusCodes.Status200OK, contentType: IcomContentTypes.Xml)
            .Produces(StatusCodes.Status200OK, contentType: IcomContentTypes.MultipartMixed)
            .Produces(StatusCodes.Status204NoContent);
}
