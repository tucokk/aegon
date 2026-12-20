using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Abstractions.Validation;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Features.Messages.ReceiveMessages;
using Aegon.Modules.Bacen.Icom;
using Aegon.Modules.Bacen.Simulator;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Simulator;

// Puts messages on the output stream of a PSP, as if the SPI had generated them
internal sealed class EnqueueOutboundMessages
{
    internal sealed record Command(string Ispb, IReadOnlyList<byte[]> Messages) : ICommand<string[]>;

    internal sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.Ispb)
                .Matches($"^[0-9]{{{InboundMessage.IspbLength}}}$").WithError(InboundMessageErrors.IspbInvalid);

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
        IDateTimeProvider dateTimeProvider) : ICommandHandler<Command, string[]>
    {
        public async Task<Result<string[]>> Handle(Command request, CancellationToken cancellationToken)
        {
            DateTime utcNow = dateTimeProvider.UtcNow;

            OutboundMessage[] messages = request.Messages
                .Select(content => OutboundMessage.Enqueue(request.Ispb, content, utcNow))
                .ToArray();

            dbContext.OutboundMessages.AddRange(messages);
            await dbContext.SaveChangesAsync(cancellationToken);

            return messages.Select(m => m.ResourceId.Value).ToArray();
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
