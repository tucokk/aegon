using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Icom;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, sections 2.2.2 and 2.2.2.9
internal sealed class StartStream
{
    internal sealed record Command(string Ispb, int MaxMessages) : ICommand<StreamRead>;

    internal sealed class Handler(
        BacenDbContext dbContext,
        StreamDelivery delivery,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, StreamRead>
    {
        public async Task<Result<StreamRead>> Handle(Command request, CancellationToken cancellationToken)
        {
            DateTime utcNow = dateTimeProvider.UtcNow;
            DateTime activeSince = utcNow - delivery.Options.IdleTimeout;

            int openStreams = await dbContext.OutboundStreams.CountAsync(
                s => s.Ispb == request.Ispb &&
                     s.Status == OutboundStreamStatus.Open &&
                     s.LastActivityAtUtc >= activeSince,
                cancellationToken);

            if (openStreams >= delivery.Options.MaxStreamsPerIspb)
            {
                return IcomErrors.TooManyStreams;
            }

            var stream = OutboundStream.Open(request.Ispb, utcNow);
            dbContext.OutboundStreams.Add(stream);

            return await delivery.ReadAsync(stream, request.MaxMessages, cancellationToken);
        }
    }

    internal sealed class Endpoint : IIcomEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("api/v1/out/{ispb:ispb}/stream/start", async (
                    string ispb,
                    HttpContext context,
                    ISender sender,
                    CancellationToken cancellationToken) =>
                {
                    if (!StreamRequest.TryParse(context.Request, out StreamRequest streamRequest))
                    {
                        return IcomResults.Problem(IcomErrors.NotAcceptable);
                    }

                    Result<StreamRead> result = await sender.Send(
                        new Command(ispb, streamRequest.MaxMessages),
                        cancellationToken);

                    return result.IsSuccess
                        ? new StreamReadResult(result.Value, streamRequest)
                        : IcomResults.Problem(result.Error);
                })
                .WithSummary("Open a stream and read the first messages")
                .ProducesStreamRead()
                .ProducesIcomProblems(StatusCodes.Status406NotAcceptable, StatusCodes.Status429TooManyRequests);
        }
    }
}
