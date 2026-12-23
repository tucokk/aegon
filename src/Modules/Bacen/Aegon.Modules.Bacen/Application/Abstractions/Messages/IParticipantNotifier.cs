using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;
using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

// Only queues the notice: the caller saves it in its own transaction
internal interface IParticipantNotifier
{
    public void SendOrderToReceiver(Payment payment);

    public void InformPayerOfOutcome(Payment payment);

    public void InformReceiverOfOutcome(Payment payment);

    public void RefuseOrder(Ispb senderIspb, string endToEndId, PaymentRejectionReason reason);

    public void RefuseInstruction(InstructionSource source, string endToEndId, string reason);

    public void RefuseMessage(InboundMessage message, ValidatedMessage validated);
}
