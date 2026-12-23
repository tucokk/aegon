using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Bacen.Features.Messages;

// Runs after the 201: the ICOM does not validate on input (Manual das Interfaces de Comunicação 1.12, section 2.2.1)
internal sealed class ValidateMessage
{
    internal sealed class Handler(
        BacenDbContext dbContext,
        IMessageValidator validator,
        IParticipantNotifier notifier,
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

            if (!validated.IsValid)
            {
                notifier.RefuseMessage(message, validated);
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
