using Aegon.Common.Application.Clock;
using Aegon.Common.Application.Messaging;
using Aegon.Common.Domain;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Domain.PiAccounts;
using Aegon.Modules.Bacen.Features.Failures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Aegon.Modules.Bacen.Features.Payments;

internal sealed class ProcessPaymentStatusReport
{
    internal sealed class Handler(
        BacenDbContext dbContext,
        IPaymentInstructionReader reader,
        IParticipantNotifier notifier,
        IDateTimeProvider dateTimeProvider,
        IOptions<FailureOptions> failureOptions,
        ILogger<Handler> logger) : DomainEventHandler<InboundMessageAcceptedDomainEvent>
    {
        public override async Task Handle(
            InboundMessageAcceptedDomainEvent domainEvent,
            CancellationToken cancellationToken = default)
        {
            InboundMessage message = await dbContext.InboundMessages
                .AsNoTracking()
                .SingleAsync(m => m.Id == domainEvent.InboundMessageId, cancellationToken);

            ReceivedReceiverResponses? received = reader.ReadReceiverResponses(message);
            if (received is null)
            {
                return;
            }

            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            foreach (ReceiverResponse response in received.Responses)
            {
                await ProcessAsync(received.Source, response, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task ProcessAsync(
            InstructionSource source,
            ReceiverResponse response,
            CancellationToken cancellationToken)
        {
            Result<EndToEndIdentifier> endToEndIdentifier = EndToEndIdentifier.Create(response.EndToEndId);

            Payment? payment = endToEndIdentifier.IsFailure
                ? null
                : await dbContext.Payments.SingleOrDefaultAsync(
                    p => p.EndToEndIdentifier == endToEndIdentifier.Value,
                    cancellationToken);

            if (payment is null || payment.ReceiverIspb != source.Ispb)
            {
                ReportError(source, response, "Não há pagamento aguardando resposta deste participante.");
                return;
            }

            if (IsRepeated(payment, response.Status))
            {
                notifier.InformReceiverOfOutcome(payment);
                return;
            }

            Dictionary<Ispb, PiAccount> accounts = (await dbContext.LockPiAccountsAsync(
                    [payment.PayerIspb, payment.ReceiverIspb],
                    cancellationToken))
                .ToDictionary(a => a.Ispb);

            // The settlement timeout takes the same locks and may have rejected the payment in the meantime
            await dbContext.Entry(payment).ReloadAsync(cancellationToken);

            if (IsRepeated(payment, response.Status))
            {
                notifier.InformReceiverOfOutcome(payment);
                return;
            }

            DateTime utcNow = dateTimeProvider.UtcNow;

            // An answer after the timeout does not settle: the SPI rejects the payment before it (AB03)
            FailureOptions failures = failureOptions.Value;
            if (failures.IsSettlementTimeoutEnabled &&
                payment.IsOverdue(utcNow, failures.SettlementTimeout) &&
                payment.RejectBySettlementTimeout(accounts[payment.PayerIspb], utcNow).IsSuccess)
            {
                notifier.InformReceiverOfOutcome(payment);
                notifier.InformPayerOfOutcome(payment);

                logger.LogInformation(
                    "Payment rejected by the settlement timeout [endToEndId: {EndToEndId}]",
                    payment.EndToEndIdentifier.Value);
                return;
            }

            Result result = response.Status switch
            {
                TransactionStatus.AcceptedByReceiver =>
                    payment.Settle(accounts[payment.PayerIspb], accounts[payment.ReceiverIspb], utcNow),
                TransactionStatus.Rejected =>
                    payment.RejectByReceiver(accounts[payment.PayerIspb], response.Reason, response.Details, utcNow),
                _ => PaymentErrors.NotAwaitingReceiver
            };

            if (result.IsFailure)
            {
                logger.LogWarning(
                    "Payment status report not applied [endToEndId: {EndToEndId}, status: {Status}, error: {Error}]",
                    payment.EndToEndIdentifier.Value,
                    response.Status,
                    result.Error.Code);

                ReportError(source, response, "A resposta não corresponde à situação do pagamento.");
                return;
            }

            notifier.InformReceiverOfOutcome(payment);
            notifier.InformPayerOfOutcome(payment);

            logger.LogInformation(
                "Payment {Status} [endToEndId: {EndToEndId}, reason: {Reason}]",
                payment.Status,
                payment.EndToEndIdentifier.Value,
                payment.RejectionReason);
        }

        // A late answer to a payment already rejected by the timeout gets the AB03 again
        private static bool IsRepeated(Payment payment, TransactionStatus status) =>
            (status == TransactionStatus.AcceptedByReceiver && payment.Status == PaymentStatus.Settled) ||
            (status == TransactionStatus.Rejected && payment.Status == PaymentStatus.RejectedByReceiver) ||
            payment.RejectionReason == PaymentRejectionReason.SettlementTimeout;

        private void ReportError(InstructionSource source, ReceiverResponse response, string description) =>
            notifier.RefuseInstruction(source, response.EndToEndId, description);
    }
}
