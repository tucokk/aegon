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

namespace Aegon.Modules.Bacen.Features.Payments.ProcessPaymentStatusReport;

internal sealed class ProcessPaymentStatusReport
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
            if (domainEvent.Definition != MessageDefinitions.Pacs002)
            {
                return;
            }

            InboundMessage message = await dbContext.InboundMessages
                .AsNoTracking()
                .SingleAsync(m => m.Id == domainEvent.InboundMessageId, cancellationToken);

            PaymentStatusReportMessage report = PaymentStatusReport.Read(message.Content);

            await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            foreach (PaymentStatusEntry entry in report.Entries)
            {
                await ProcessAsync(report, entry, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        private async Task ProcessAsync(
            PaymentStatusReportMessage report,
            PaymentStatusEntry entry,
            CancellationToken cancellationToken)
        {
            Result<EndToEndIdentifier> endToEndIdentifier = EndToEndIdentifier.Create(entry.EndToEndId);

            Payment? payment = endToEndIdentifier.IsFailure
                ? null
                : await dbContext.Payments.SingleOrDefaultAsync(
                    p => p.EndToEndIdentifier == endToEndIdentifier.Value,
                    cancellationToken);

            if (payment is null || payment.ReceiverIspb != report.SenderIspb)
            {
                ReportError(report, entry, "Não há pagamento aguardando resposta deste participante.");
                return;
            }

            if (IsRepeated(payment, entry.Status))
            {
                messenger.NotifyReceiver(payment);
                return;
            }

            Dictionary<Ispb, PiAccount> accounts = (await dbContext.LockPiAccountsAsync(
                    [payment.PayerIspb, payment.ReceiverIspb],
                    cancellationToken))
                .ToDictionary(a => a.Ispb);

            DateTime utcNow = dateTimeProvider.UtcNow;

            Result result = entry.Status switch
            {
                TransactionStatus.AcceptedByReceiver =>
                    payment.Settle(accounts[payment.PayerIspb], accounts[payment.ReceiverIspb], utcNow),
                TransactionStatus.Rejected =>
                    payment.RejectByReceiver(accounts[payment.PayerIspb], entry.Reason, entry.AdditionalInformation, utcNow),
                _ => PaymentErrors.NotAwaitingReceiver
            };

            if (result.IsFailure)
            {
                logger.LogWarning(
                    "Payment status report not applied [endToEndId: {EndToEndId}, status: {Status}, error: {Error}]",
                    payment.EndToEndIdentifier.Value,
                    entry.Status,
                    result.Error.Code);

                ReportError(report, entry, "A resposta não corresponde à situação do pagamento.");
                return;
            }

            messenger.NotifyReceiver(payment);
            messenger.NotifyPayer(payment);

            logger.LogInformation(
                "Payment {Status} [endToEndId: {EndToEndId}, reason: {Reason}]",
                payment.Status,
                payment.EndToEndIdentifier.Value,
                payment.RejectionReason);
        }

        private static bool IsRepeated(Payment payment, TransactionStatus status) =>
            (status == TransactionStatus.AcceptedByReceiver && payment.Status == PaymentStatus.Settled) ||
            (status == TransactionStatus.Rejected && payment.Status == PaymentStatus.RejectedByReceiver);

        private void ReportError(PaymentStatusReportMessage report, PaymentStatusEntry entry, string description) =>
            messenger.ReportProcessingError(report.SenderIspb, report.MessageId, entry.EndToEndId, description);
    }
}
