using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;

// Without a reason the transfer is accepted
internal sealed record TransferAnswer(string EndToEndId, PaymentRejectionReason? RejectionReason)
{
    public bool IsAccepted => RejectionReason is null;
}
