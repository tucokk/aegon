using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Application.Abstractions.Messages;

internal sealed record ReceivedReceiverResponses(
    InstructionSource Source, 
    IReadOnlyList<ReceiverResponse> Responses);

internal sealed record ReceiverResponse(
    string EndToEndId,
    TransactionStatus Status,
    PaymentRejectionReason? Reason,
    string? Details);
