using Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;
using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;
using Aegon.Modules.Bacen.Infrastructure.Iso20022;

namespace Aegon.Modules.Bacen.Infrastructure.Messaging;

internal sealed class SimulatedPspMessages : ISimulatedPspMessages
{
    public IReadOnlyList<ReceivedTransfer>? ReadTransfers(OutboundMessage message)
    {
        if (message.Definition != MessageDefinitions.Pacs008)
        {
            return null;
        }

        return CreditTransfer.Read(message.Content).Transactions
            .Select(t => new ReceivedTransfer(
                t.EndToEndId, 
                t.ReceiverAccount.Number, 
                t.ReceiverAccount.Agency))
            .ToList();
    }

    public byte[] WriteAnswer(Ispb pspIspb, TransferAnswer answer, DateTime utcNow) =>
        PaymentStatusReport.Answer(
            pspIspb,
            answer.IsAccepted
                ? new PaymentStatusEntry(answer.EndToEndId, TransactionStatus.AcceptedByReceiver)
                : new PaymentStatusEntry(answer.EndToEndId, TransactionStatus.Rejected, answer.RejectionReason),
            utcNow);

    public byte[] WriteTransfer(Ispb pspIspb, OutgoingTransfer transfer, DateTime utcNow) =>
        CreditTransfer.Initiate(pspIspb, transfer, utcNow);
}
