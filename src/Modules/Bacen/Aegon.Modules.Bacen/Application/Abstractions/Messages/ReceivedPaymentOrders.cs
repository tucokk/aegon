using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

internal sealed record ReceivedPaymentOrders(
    InstructionSource Source,
    IReadOnlyList<ReceivedPaymentOrder> Orders);

// An order that could not even be read carries only the rejection reason
internal sealed record ReceivedPaymentOrder(
    string EndToEndId,
    PaymentOrder? Order, 
    PaymentRejectionReason? RejectionReason);
