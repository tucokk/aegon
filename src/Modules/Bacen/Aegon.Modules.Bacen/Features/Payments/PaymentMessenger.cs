using Aegon.Common.Application.Clock;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Iso20022;

namespace Aegon.Modules.Bacen.Features.Payments;

internal sealed class PaymentMessenger(BacenDbContext dbContext, IDateTimeProvider dateTimeProvider)
{
    public void ForwardToReceiver(Payment payment) =>
        Enqueue(payment.ReceiverIspb, CreditTransfer.Forward(payment, dateTimeProvider.UtcNow));

    public void NotifyPayer(Payment payment) =>
        Notify(payment.PayerIspb, payment, TransactionStatus.SettledForPayer);

    public void NotifyReceiver(Payment payment) =>
        Notify(payment.ReceiverIspb, payment, TransactionStatus.SettledForReceiver);

    public void RejectOrder(Ispb payerIspb, string endToEndId, PaymentRejectionReason reason) =>
        Enqueue(payerIspb, PaymentStatusReport.Create(
            payerIspb,
            new PaymentStatusEntry(endToEndId, TransactionStatus.Rejected, reason),
            dateTimeProvider.UtcNow));

    public void ReportProcessingError(Ispb ispb, string messageId, string endToEndId, string description) =>
        Enqueue(ispb, Admi002.Create(
            ispb,
            messageId,
            MessageRejection.ProcessingError(endToEndId, description),
            dateTimeProvider.UtcNow));

    private void Notify(Ispb ispb, Payment payment, TransactionStatus settledStatus)
    {
        DateTime utcNow = dateTimeProvider.UtcNow;

        PaymentStatusEntry entry = payment.Status == PaymentStatus.Settled
            ? new PaymentStatusEntry(
                payment.EndToEndIdentifier.Value,
                settledStatus,
                SettledAtUtc: payment.SettledAtUtc,
                AccountingDate: AccountingDate.Of(payment.SettledAtUtc!.Value))
            : new PaymentStatusEntry(
                payment.EndToEndIdentifier.Value,
                TransactionStatus.Rejected,
                payment.RejectionReason,
                payment.RejectionDetails);

        Enqueue(ispb, PaymentStatusReport.Create(ispb, entry, utcNow));
    }

    private void Enqueue(Ispb ispb, byte[] content) =>
        dbContext.OutboundMessages.Add(OutboundMessage.Enqueue(ispb, content, dateTimeProvider.UtcNow));
}
