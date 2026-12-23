using Aegon.Common.Application.Clock;
using Aegon.Modules.Bacen.Application.Abstractions.Messages;
using Aegon.Modules.Bacen.Database;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;

namespace Aegon.Modules.Bacen.Infrastructure.Messaging;

internal sealed class IcomParticipantNotifier(
    BacenDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IParticipantNotifier
{
    public void SendOrderToReceiver(Payment payment) =>
        Enqueue(payment.ReceiverIspb, MessageDefinitions.Pacs008, CreditTransfer.Forward(payment, dateTimeProvider.UtcNow));

    public void InformPayerOfOutcome(Payment payment) =>
        Notify(payment.PayerIspb, payment, TransactionStatus.SettledForPayer);

    public void InformReceiverOfOutcome(Payment payment) =>
        Notify(payment.ReceiverIspb, payment, TransactionStatus.SettledForReceiver);

    public void RefuseOrder(Ispb senderIspb, string endToEndId, PaymentRejectionReason reason) =>
        Enqueue(senderIspb, MessageDefinitions.Pacs002, PaymentStatusReport.Create(
            senderIspb,
            new PaymentStatusEntry(endToEndId, TransactionStatus.Rejected, reason),
            dateTimeProvider.UtcNow));

    public void RefuseInstruction(InstructionSource source, string endToEndId, string reason) =>
        Enqueue(source.Ispb, MessageDefinitions.Admi002, MessageReject.Create(
            source.Ispb,
            source.Reference,
            MessageRejections.ProcessingError(endToEndId, reason),
            dateTimeProvider.UtcNow));

    public void RefuseMessage(InboundMessage message, ValidatedMessage validated)
    {
        // An admi.002 is never answered with another one
        if (validated.Definition == MessageReject.Definition)
        {
            return;
        }

        string reference = validated.Reference ?? $"R{message.ResourceId.Value}";

        Enqueue(message.Ispb, MessageDefinitions.Admi002, MessageReject.Create(message.Ispb, reference, validated.Rejection!, dateTimeProvider.UtcNow));
    }

    private void Notify(Ispb ispb, Payment payment, TransactionStatus settledStatus)
    {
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

        Enqueue(ispb, MessageDefinitions.Pacs002, PaymentStatusReport.Create(ispb, entry, dateTimeProvider.UtcNow));
    }

    private void Enqueue(Ispb ispb, string definition, byte[] content) =>
        dbContext.OutboundMessages.Add(OutboundMessage.Enqueue(ispb, definition, content, dateTimeProvider.UtcNow));
}
