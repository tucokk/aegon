using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Features.PiAccounts;
using Aegon.Modules.Bacen.Iso20022;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace Aegon.Modules.Bacen.Features.Payments.ProcessCreditTransfer;

internal sealed class ProcessCreditTransfer
{
    internal sealed class Handler(
        BacenDbContext dbContext,
        PaymentMessenger messenger,
        IDateTimeProvider dateTimeProvider,
        ILogger<Handler> logger) : DomainEventHandler<InboundMessageAcceptedDomainEvent>
    {
        public override async Task Handle(
            InboundMessageAcceptedDomainEvent domainEvent,
            CancellationToken cancellationToken = default)
        {
            if (domainEvent.Definition != MessageDefinitions.Pacs008)
            {
                return;
            }

            InboundMessage message = await dbContext.InboundMessages
                .AsNoTracking()
                .SingleAsync(m => m.Id == domainEvent.InboundMessageId, cancellationToken);

            CreditTransferMessage order = CreditTransfer.Read(message.Content);

            await using IDbContextTransaction transaction = await dbContext.Database
                .BeginTransactionAsync(cancellationToken);
            
            if (order.Transactions.Count != order.DeclaredTransactions ||
                order.Transactions.Count > Payment.MaxTransactionsPerOrder)
            {
                foreach (CreditTransferTransaction rejected in order.Transactions)
                {
                    messenger.RejectOrder(
                        order.SenderIspb,
                        rejected.EndToEndId, 
                        PaymentRejectionReason.InvalidNumberOfTransactions);
                }
            }
            else
            {
                foreach (CreditTransferTransaction creditTransfer in order.Transactions)
                {
                    await ProcessAsync(order, creditTransfer, cancellationToken);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task ProcessAsync(
            CreditTransferMessage order,
            CreditTransferTransaction creditTransfer,
            CancellationToken cancellationToken)
        {
            DateTime utcNow = dateTimeProvider.UtcNow;

            Result<EndToEndIdentifier> endToEndIdentifier = EndToEndIdentifier.Create(creditTransfer.EndToEndId);
            if (endToEndIdentifier.IsFailure)
            {
                messenger.RejectOrder(
                    order.SenderIspb, 
                    creditTransfer.EndToEndId, 
                    PaymentRejectionReason.InvalidEndToEndIdentifier);
                
                return;
            }

            Payment? existing = await dbContext.Payments
                .SingleOrDefaultAsync(p => p.EndToEndIdentifier == endToEndIdentifier.Value, cancellationToken);

            if (existing is not null)
            {
                Repeat(order, creditTransfer, existing, utcNow);
                return;
            }

            Dictionary<Ispb, PiAccount> accounts = (await dbContext.LockPiAccountsAsync(
                    [creditTransfer.PayerIspb, creditTransfer.ReceiverIspb],
                    cancellationToken))
                .ToDictionary(a => a.Ispb);

            var paymentOrder = new PaymentOrder(
                endToEndIdentifier.Value,
                order.SenderIspb,
                creditTransfer.PayerIspb,
                creditTransfer.ReceiverIspb,
                creditTransfer.Amount,
                creditTransfer.Priority,
                creditTransfer.ServiceLevel,
                creditTransfer.OriginalInstruction);

            var payment = Payment.Initiate(
                paymentOrder,
                accounts.GetValueOrDefault(creditTransfer.PayerIspb),
                accounts.GetValueOrDefault(creditTransfer.ReceiverIspb),
                utcNow);

            dbContext.Payments.Add(payment);

            if (payment.Status == PaymentStatus.AwaitingReceiver)
            {
                messenger.ForwardToReceiver(payment);
            }
            else
            {
                // A rejected order never reaches the receiver, so the response goes to whoever sent it
                messenger.RejectOrder(
                    order.SenderIspb, 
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
            CreditTransferMessage order,
            CreditTransferTransaction creditTransfer,
            Payment existing,
            DateTime utcNow)
        {
            switch (existing.Repeat(creditTransfer.OriginalInstruction, utcNow))
            {
                case RepeatedOrderOutcome.RepeatResponse:
                    messenger.NotifyPayer(existing);
                    break;
                case RepeatedOrderOutcome.ConflictingContent:
                    messenger.ReportProcessingError(
                        order.SenderIspb,
                        order.MessageId,
                        creditTransfer.EndToEndId,
                        "Operação com o mesmo identificador e conteúdo diferente.");
                    break;
                case RepeatedOrderOutcome.IdentifierExpired:
                    messenger.RejectOrder(order.SenderIspb, creditTransfer.EndToEndId, PaymentRejectionReason.InvalidEndToEndIdentifier);
                    break;
                case RepeatedOrderOutcome.StillInProgress:
                    break;
            }
        }
    }
}
