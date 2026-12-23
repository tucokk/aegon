using Aegon.Modules.Bacen.Domain;
using Aegon.Modules.Bacen.Domain.Payments;

namespace Aegon.Modules.Bacen.Application.Abstractions.SimulatedPsp;

internal sealed record OutgoingTransfer(
    EndToEndIdentifier EndToEndIdentifier,
    Ispb ReceiverIspb,
    decimal Amount,
    UserAccount Payer,
    UserAccount Receiver,
    string? Description);

// Name: only the payer carries it in the pacs.008
internal sealed record UserAccount(
    string Document,
    string? Agency,
    string Number,
    AccountType Type,
    string? Name = null);
