using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Messages;

namespace Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;

// The messages the simulated PSP reads from and writes to the SPI
internal interface ISimulatedPspMessages
{
    // Null when the message is not a payment order
    public IReadOnlyList<ReceivedTransfer>? ReadTransfers(OutboundMessage message);

    public byte[] WriteAnswer(Ispb pspIspb, TransferAnswer answer, DateTime utcNow);

    public byte[] WriteTransfer(Ispb pspIspb, OutgoingTransfer transfer, DateTime utcNow);
}
