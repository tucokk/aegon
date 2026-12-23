using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Streams;
using Aegon.Modules.Bacen.Icom;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore.Storage;

namespace Aegon.Modules.Bacen.Features.Streams;

// Manual das Interfaces de Comunicação 1.12, section 2.2.2.2
internal sealed class ReadStream
{
    internal sealed record Command(string Ispb, string PullToken, int MaxMessages) : ICommand<StreamRead>;

    internal sealed class Handler(BacenDbContext dbContext, StreamDelivery delivery) 
        : ICommandHandler<Command, StreamRead>
    {
        public async Task<Result<StreamRead>> Handle(Command request, CancellationToken cancellationToken)
        {
            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            if (!Ispb.Create(request.Ispb).TryGetValue(out Ispb ispb, out Error ispbError))
            {
                return ispbError;
            }

            Result<OutboundStream> streamResult = await delivery.OpenStreamWithLockAsync(
                ispb, 
                request.PullToken,
                cancellationToken);

            if (!streamResult.TryGetValue(out OutboundStream stream, out Error streamError))
            {
                return streamError;
            }

            StreamRead read;
            if (request.PullToken != stream.CurrentToken)
            {
                // The previous token means the PSP lost the last answer: the same messages go again
                read = await delivery.RedeliverAsync(stream, request.MaxMessages, cancellationToken);
            }
            else
            {
                // Asking for the next read confirms the messages delivered with this token
                await delivery.AcknowledgeAsync(stream, request.PullToken, cancellationToken);
                read = await delivery.ReadAsync(stream, request.MaxMessages, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return read;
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
