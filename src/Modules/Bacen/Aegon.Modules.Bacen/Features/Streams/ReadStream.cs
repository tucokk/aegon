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

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, section 2.2.2.2
internal sealed class ReadStream
{
    internal sealed record Command(string Ispb, string PullToken, int MaxMessages) : ICommand<StreamRead>;

    internal sealed class Handler(
        BacenDbContext dbContext,
        StreamDelivery delivery,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, StreamRead>
    {
        public async Task<Result<StreamRead>> Handle(Command request, CancellationToken cancellationToken)
        {
            Result<OutboundStream> stream = await dbContext.FindOpenStreamAsync(
                request.Ispb,
                request.PullToken,
                dateTimeProvider.UtcNow,
                delivery.Options.IdleTimeout,
                cancellationToken);

            if (stream.IsFailure)
            {
                return stream.Error;
            }

            // The previous token means the PSP lost the last answer: the same messages go again
            if (request.PullToken != stream.Value.CurrentToken)
            {
                return await delivery.RedeliverAsync(stream.Value, request.MaxMessages, cancellationToken);
            }

            // Asking for the next read confirms the messages delivered with this token
            await delivery.AcknowledgeAsync(stream.Value, request.PullToken, cancellationToken);

            return await delivery.ReadAsync(stream.Value, request.MaxMessages, cancellationToken);
        }
    }

    internal sealed class Endpoint : IIcomEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("api/v1/out/{ispb:ispb}/stream/{pullToken}", async (
                    string ispb,
                    string pullToken,
                    HttpContext context,
                    ISender sender,
                    CancellationToken cancellationToken) =>
                {
                    if (!StreamRequest.TryParse(context.Request, out StreamRequest streamRequest))
                    {
                        return IcomResults.Problem(IcomErrors.NotAcceptable);
                    }

                    Result<StreamRead> result = await sender.Send(
                        new Command(ispb, pullToken, streamRequest.MaxMessages),
                        cancellationToken);

                    return result.IsSuccess
                        ? new StreamReadResult(result.Value, streamRequest)
                        : IcomResults.Problem(result.Error);
                })
                .WithSummary("Read the next messages of a stream (path from PI-Pull-Next)")
                .ProducesStreamRead()
                .ProducesIcomProblems(
                    StatusCodes.Status404NotFound,
                    StatusCodes.Status406NotAcceptable,
                    StatusCodes.Status410Gone);
        }
    }
}
