using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Iso20022;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Bacen.Features.Messages.ValidateMessage;

// Runs after the 201: the ICOM does not validate on input (Manual das Interfaces de Comunicação 1.12, section 2.2.1)
internal sealed class ValidateMessage
{
    internal sealed class Handler(
        BacenDbContext dbContext,
        MessageValidator validator,
        IDateTimeProvider dateTimeProvider,
        ILogger<Handler> logger) : DomainEventHandler<InboundMessageReceivedDomainEvent>
    {
        public override async Task Handle(
            InboundMessageReceivedDomainEvent domainEvent,
            CancellationToken cancellationToken = default)
        {
            InboundMessage message = await dbContext.InboundMessages
                .SingleAsync(m => m.Id == domainEvent.InboundMessageId, cancellationToken);

            DateTime utcNow = dateTimeProvider.UtcNow;
            ValidatedMessage validated = validator.Validate(message.Content, message.Ispb);

            Result result = validated.IsValid
                ? message.Accept(validated.Definition!, utcNow)
                : message.Reject(validated.Definition, utcNow);
            
            if (result.IsFailure)
            {
                logger.LogWarning(
                    "Message not validated [ispb: {Ispb}, resourceId: {ResourceId}, error: {Error}]",
                    message.Ispb,
                    message.ResourceId.Value,
                    result.Error.Code);

                return;
            }

            // An admi.002 is never answered with another one
            if (!validated.IsValid && validated.Definition != Admi002.Definition)
            {
                string reference = validated.BusinessMessageId ?? $"R{message.ResourceId.Value}";
                byte[] admi002 = Admi002.Create(message.Ispb, reference, validated.Rejection!, utcNow);

                dbContext.OutboundMessages.Add(OutboundMessage.Enqueue(message.Ispb, admi002, utcNow));
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Message {Status} [ispb: {Ispb}, resourceId: {ResourceId}, reason: {Reason}]",
                message.Status,
                message.Ispb,
                message.ResourceId.Value,
                validated.Rejection?.Reason);
        }
    }
}
