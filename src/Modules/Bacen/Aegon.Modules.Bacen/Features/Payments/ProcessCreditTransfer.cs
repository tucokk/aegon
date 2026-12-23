using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Bacen.Features.Payments;

internal sealed class ProcessCreditTransfer
{
    internal sealed class Handler(
        BacenDbContext dbContext,
        IPaymentInstructionReader reader,
        IParticipantNotifier notifier,
        IDateTimeProvider dateTimeProvider,
        ILogger<Handler> logger) : DomainEventHandler<InboundMessageAcceptedDomainEvent>
    {
        public override async Task Handle(
            InboundMessageAcceptedDomainEvent domainEvent,
            CancellationToken cancellationToken = default)
        {
            InboundMessage message = await dbContext.InboundMessages
                .AsNoTracking()
                .SingleAsync(m => m.Id == domainEvent.InboundMessageId, cancellationToken);

            ReceivedPaymentOrders? received = reader.ReadPaymentOrders(message);
            if (received is null)
            {
                return;
            }

            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            foreach (ReceivedPaymentOrder order in received.Orders)
            {
                if (order.Order is null)
                {
                    notifier.RefuseOrder(received.Source.Ispb, order.EndToEndId, order.RejectionReason!.Value);
                    continue;
                }

                await ProcessAsync(received.Source, order.Order, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task ProcessAsync(
            InstructionSource source,
            PaymentOrder order,
            CancellationToken cancellationToken)
        {
            DateTime utcNow = dateTimeProvider.UtcNow;

            Payment? existing = await dbContext.Payments
                .SingleOrDefaultAsync(p => p.EndToEndIdentifier == order.EndToEndIdentifier, cancellationToken);

            if (existing is not null)
            {
                Repeat(source, order, existing, utcNow);
                return;
            }

            Dictionary<Ispb, PiAccount> accounts = (await dbContext.LockPiAccountsAsync(
                    [order.PayerIspb, order.ReceiverIspb],
                    cancellationToken))
                .ToDictionary(a => a.Ispb);

            var payment = Payment.Initiate(
                order,
                accounts.GetValueOrDefault(order.PayerIspb),
                accounts.GetValueOrDefault(order.ReceiverIspb),
                utcNow);

            dbContext.Payments.Add(payment);

            if (payment.Status == PaymentStatus.AwaitingReceiver)
            {
                notifier.SendOrderToReceiver(payment);
            }
            else
            {
                // A rejected order never reaches the receiver, so the response goes to whoever sent it
                notifier.RefuseOrder(
                    source.Ispb,
                    payment.EndToEndIdentifier.Value,
                    payment.RejectionReason!.Value);
            }

            logger.LogInformation(
                "Payment order {Status} [endToEndId: {EndToEndId}, payer: {Payer}, receiver: {Receiver}, reason: {Reason}]",
                payment.Status,
                payment.EndToEndIdentifier.Value,
                payment.PayerIspb,
                payment.ReceiverIspb,
                payment.RejectionReason);
        }

        private void Repeat(
            InstructionSource source,
            PaymentOrder order,
            Payment existing,
            DateTime utcNow)
        {
            switch (existing.Repeat(order.OriginalInstruction, utcNow))
            {
                case RepeatedOrderOutcome.RepeatResponse:
                    notifier.InformPayerOfOutcome(existing);
                    break;
                case RepeatedOrderOutcome.ConflictingContent:
                    notifier.RefuseInstruction(
                        source,
                        order.EndToEndIdentifier.Value,
                        "Operação com o mesmo identificador e conteúdo diferente.");
                    break;
                case RepeatedOrderOutcome.IdentifierExpired:
                    notifier.RefuseOrder(
                        source.Ispb,
                        order.EndToEndIdentifier.Value,
                        PaymentRejectionReason.InvalidEndToEndIdentifier);
                    break;
                case RepeatedOrderOutcome.StillInProgress:
                    break;
            }
        }
    }
}
