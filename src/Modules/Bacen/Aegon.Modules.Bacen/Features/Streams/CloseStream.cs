using Aegon.Common.Application.Clock;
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

// Manual das Interfaces de Comunicação 1.12, section 2.2.2.3
internal sealed class CloseStream
{
    internal sealed record Command(string Ispb, string PullToken) : ICommand;

    internal sealed class Handler(
        BacenDbContext dbContext,
        StreamDelivery delivery,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command>
    {
        public async Task<Result> Handle(Command request, CancellationToken cancellationToken)
        {
            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            Result<OutboundStream> stream = await delivery.OpenStreamWithLockAsync(Ispb.Create(request.Ispb).Value, request.PullToken, cancellationToken);

            if (stream.IsFailure)
            {
                return stream.Error;
            }

            // The previous token means the last answer was lost: nothing to confirm
            if (request.PullToken == stream.Value.CurrentToken)
            {
                await delivery.AcknowledgeAsync(stream.Value, request.PullToken, cancellationToken);
            }

            stream.Value.Close(dateTimeProvider.UtcNow);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return Result.Success();
        }
    }

    internal sealed class Endpoint : IIcomEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("api/v1/out/{ispb:ispb}/stream/{pullToken}", async (
                    string ispb,
                    string pullToken,
                    ISender sender,
                    CancellationToken cancellationToken) =>
                {
                    Result result = await sender.Send(new Command(ispb, pullToken), cancellationToken);

                    return result.IsSuccess
                        ? Results.Ok()
                        : IcomResults.Problem(result.Error);
                })
                .WithSummary("Confirm the last read and close the stream")
                .Produces(StatusCodes.Status200OK)
                .ProducesIcomProblems(StatusCodes.Status404NotFound, StatusCodes.Status410Gone);
        }
    }
}
