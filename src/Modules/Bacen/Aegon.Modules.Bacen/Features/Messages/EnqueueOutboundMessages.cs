using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Application.Abstractions;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Features.Messages;
using Aegon.Modules.Bacen.Icom;
using Aegon.Modules.Bacen.Simulator;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Messages;

internal sealed class EnqueueOutboundMessages
{
    internal sealed record Command(string Ispb, IReadOnlyList<byte[]> Messages) : ICommand<string[]>;

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.Ispb)
                .Must(IspbRouteConstraint.IsValid).WithError(IspbErrors.InvalidFormat);

            RuleFor(c => c.Messages)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithError(InboundMessageErrors.MessagesRequired)
                .Must(m => m.Count <= InboundMessage.MaxPerRequest).WithError(InboundMessageErrors.TooManyMessages);

            RuleForEach(c => c.Messages)
                .NotEmpty().WithError(InboundMessageErrors.ContentRequired);
        }
    }

    internal sealed class Handler(
        BacenDbContext dbContext,
        IMessageValidator validator,
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, string[]>
    {
        public async Task<Result<string[]>> Handle(Command request, CancellationToken cancellationToken)
        {
            DateTime utcNow = dateTimeProvider.UtcNow;
            var resourceIds = new List<string>();

            // One insert at a time: EF orders a batch by key, and the sequence must follow the request order
            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            foreach (byte[] content in request.Messages)
            {
                var message = OutboundMessage.Enqueue(
                    Ispb.Create(request.Ispb).Value,
                    validator.IdentifyDefinition(content),
                    content,
                    utcNow);

                dbContext.OutboundMessages.Add(message);
                
                await dbContext.SaveChangesAsync(cancellationToken);

                resourceIds.Add(message.ResourceId.Value);
            }

            await transaction.CommitAsync(cancellationToken);

            return resourceIds.ToArray();
        }
    }

    internal sealed class Endpoint : ISimulatorEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("api/v1/simulator/out/{ispb:ispb}/msgs", async (
                    string ispb,
                    HttpContext context,
                    ISender sender,
                    IOptions<IcomOptions> options,
                    CancellationToken cancellationToken) =>
                {
                    Result<IReadOnlyList<byte[]>> messages = await InboundRequestReader.ReadAsync(
                        context.Request,
                        options.Value.MaxRequestBodySizeInBytes,
                        cancellationToken);

                    if (messages.IsFailure)
                    {
                        return IcomResults.Problem(messages.Error);
                    }

                    Result<string[]> result = await sender.Send(new Command(ispb, messages.Value), cancellationToken);
                    if (result.IsFailure)
                    {
                        return IcomResults.Problem(result.Error);
                    }

                    context.Response.Headers["PI-ResourceId"] = string.Join(',', result.Value);

                    return Results.StatusCode(StatusCodes.Status201Created);
                })
                .WithSummary("Put messages on the output stream of a PSP")
                .AcceptsIcomMessages()
                .Produces(StatusCodes.Status201Created)
                .ProducesIcomProblems(
                    StatusCodes.Status400BadRequest,
                    StatusCodes.Status411LengthRequired,
                    StatusCodes.Status413PayloadTooLarge,
                    StatusCodes.Status415UnsupportedMediaType);
        }
    }
}
