using Aegon.Modules.Bacen.Domain.Messages;

namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

// Null when the message carries another kind of instruction
internal interface IPaymentInstructionReader
{
    public ReceivedPaymentOrders? ReadPaymentOrders(InboundMessage message);

    public ReceivedReceiverResponses? ReadReceiverResponses(InboundMessage message);
}
