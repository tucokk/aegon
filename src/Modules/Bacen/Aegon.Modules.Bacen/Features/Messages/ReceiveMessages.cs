using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Application.Abstractions;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Features.Failures;
using Aegon.Modules.Bacen.Icom;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Messages;

// Manual das Interfaces de Comunicação 1.12, section 2.2.1
internal sealed class ReceiveMessages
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
        IDateTimeProvider dateTimeProvider,
        BacenDbContext dbContext,
        ILogger<Handler> logger) : ICommandHandler<Command, string[]>
    {
        public async Task<Result<string[]>> Handle(
            Command request, 
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;
            var ispb = Ispb.Create(request.Ispb).Value;

            var messages = request.Messages
                .Select(content => InboundMessage.Receive(ispb, content, utcNow))
                .ToArray();

            dbContext.InboundMessages.AddRange(messages);
            await dbContext.SaveChangesAsync(cancellationToken);

            var resourceIds = messages.Select(m => m.ResourceId.Value)
                .ToArray();
            
            logger.LogInformation(
                "Messages received [ispb: {Ispb}, resourceIds: {ResourceIds}]",
                request.Ispb,
                resourceIds);

            return resourceIds;
        }
    }

    internal sealed class Endpoint : IIcomEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("api/v1/in/{ispb:ispb}/msgs", async (
                string ispb,
                HttpContext context,
                ISender sender,
                IOptions<IcomOptions> options,
                TokenBucket tokenBucket,
                IMessageCost messageCost,
                CancellationToken cancellationToken) =>
            {
                var messages = await InboundRequestReader.ReadAsync(
                    context.Request,
                    options.Value.MaxRequestBodySizeInBytes,
                    cancellationToken);

                if (messages.IsFailure)
                {
                    return IcomResults.Problem(messages.Error);
                }

                // Charged when processed, by operation (section 2.2.1.5)
                decimal cost = tokenBucket.IsEnabled ? messages.Value.Sum(messageCost.Of) : 0m;
                if (!tokenBucket.TryConsume(ispb, cost, out TimeSpan retryAfter))
                {
                    context.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds)
                        .ToString(System.Globalization.CultureInfo.InvariantCulture);

                    return IcomResults.Problem(IcomErrors.TokensExhausted);
                }

                var result = await sender.Send(
                    new Command(ispb, messages.Value),
                    cancellationToken);

                if (result.IsFailure)
                {
                    return IcomResults.Problem(result.Error);
                }

                context.Response.Headers["PI-ResourceId"] = string.Join(',', result.Value);

                return Results.StatusCode(StatusCodes.Status201Created);
            })
            .WithSummary("Send one or more messages to the SPI")
            .AcceptsIcomMessages()
            .Produces(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status411LengthRequired, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status413PayloadTooLarge, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status415UnsupportedMediaType, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status429TooManyRequests, contentType: IcomContentTypes.ProblemXml);
        }
    }
}
