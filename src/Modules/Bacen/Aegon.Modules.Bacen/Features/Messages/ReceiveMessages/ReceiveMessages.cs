using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Abstractions.Validation;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Icom;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace Aegon.Modules.Bacen.Features.Messages.ReceiveMessages;

// Manual das Interfaces de Comunicação 1.12, section 2.2.1
internal sealed class ReceiveMessages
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
        IDateTimeProvider dateTimeProvider,
        BacenDbContext dbContext,
        ILogger<Handler> logger) : ICommandHandler<Command, string[]>
    {
        public async Task<Result<string[]>> Handle(
            Command request, 
            CancellationToken cancellationToken)
        {
            var utcNow = dateTimeProvider.UtcNow;

            var messages = request.Messages
                .Select(content => InboundMessage.Receive(request.Ispb, content, utcNow))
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
            app.MapPost("api/v1/in/{ispb:regex(^[0-9]{{8}}$)}/msgs", async (
                string ispb,
                HttpContext context,
                ISender sender,
                IOptions<IcomOptions> options,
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
            .AddOpenApiOperationTransformer((operation, _, _) =>
            {
                // Documentation only: Accepts() would make routing answer 415 before the ICOM rules run
                operation.RequestBody = new OpenApiRequestBody
                {
                    Required = true,
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        [IcomContentTypes.Xml] = new() { Schema = new OpenApiSchema { Type = JsonSchemaType.String } },
                        [IcomContentTypes.MultipartMixed] = new() { Schema = new OpenApiSchema { Type = JsonSchemaType.String } }
                    }
                };

                return Task.CompletedTask;
            })
            .Produces(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status411LengthRequired, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status413PayloadTooLarge, contentType: IcomContentTypes.ProblemXml)
            .Produces(StatusCodes.Status415UnsupportedMediaType, contentType: IcomContentTypes.ProblemXml);
        }
    }
}
