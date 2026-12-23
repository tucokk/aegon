using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.SimulatedPsp;

// The simulated PSP reads every message the SPI sends it. It answers the payment orders
// (Manual de Fluxos 2.1, section 3.1.1, steps 8 and 9); the settlement notices need no answer
internal sealed class ConsumeMessage
{
    internal sealed class Handler(
        BacenDbContext dbContext,
        ISimulatedPspMessages messages,
        IOptions<SimulatedPspOptions> options,
        IDateTimeProvider dateTimeProvider,
        ILogger<Handler> logger) : DomainEventHandler<OutboundMessageEnqueuedDomainEvent>
    {
        public override async Task Handle(
            OutboundMessageEnqueuedDomainEvent domainEvent,
            CancellationToken cancellationToken = default)
        {
            Ispb pspIspb = Ispb.Create(options.Value.Ispb).Value;

            OutboundMessage? message = await dbContext.OutboundMessages
                .SingleOrDefaultAsync(m => m.Id == domainEvent.OutboundMessageId && m.Ispb == pspIspb, cancellationToken);

            if (message is null || message.Status == OutboundMessageStatus.Read)
            {
                return;
            }

            DateTime utcNow = dateTimeProvider.UtcNow;
            message.MarkAsRead(utcNow);

            IReadOnlyList<ReceivedTransfer> transfers = messages.ReadTransfers(message) ?? [];
            foreach (ReceivedTransfer transfer in transfers)
            {
                var answer = new TransferAnswer(
                    transfer.EndToEndId,
                    options.Value.FindRejection(transfer.ReceiverAccount, transfer.ReceiverAgency));

                dbContext.InboundMessages.Add(InboundMessage.Receive(
                    pspIspb, 
                    messages.WriteAnswer(pspIspb, answer, utcNow), 
                    utcNow));

                logger.LogInformation(
                    "Simulated PSP answered a payment order [endToEndId: {EndToEndId}, accepted: {Accepted}, reason: {Reason}]",
                    answer.EndToEndId,
                    answer.IsAccepted,
                    answer.RejectionReason);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Simulated PSP read a message [resourceId: {ResourceId}, definition: {Definition}]",
                message.ResourceId.Value,
                message.Definition);
        }
    }
}
